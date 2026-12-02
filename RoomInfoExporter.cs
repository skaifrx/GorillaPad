using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using GorillaNetworking;
using Photon.Pun;
using Photon.Realtime;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

namespace GorillaPad
{
    /// <summary>
    /// Normalized snapshot of a Gorilla Tag player's identity, VRRig, fur color, pronouns, owned cosmetics, and special creator/illustrator badges.
    /// </summary>
    public class PlayerCheckerData
    {
        public string Name = "UNKNOWN";
        public string UserId = "N/A";
        public int ColorR = 0;
        public int ColorG = 0;
        public int ColorB = 0;
        public Color RawColor = new Color(0.25f, 0.85f, 0.15f, 1f);
        public string Pronouns = string.Empty;
        public string AvailableBadges = "NONE";
        public string AllOwnedCosmeticsCommaSeparated = "NONE";
        public VRRig Rig;
        public Player PhotonPlayer;

        public string FormattedColorCode => $"{ColorR}, {ColorG}, {ColorB}";
    }

    /// <summary>
    /// Queries room codes, lobby visibility, game mode strings, disconnects cleanly,
    /// inspects VRRig colors/badges/cosmetics, and exports ROOM_CODE_&lt;CODE&gt;_INFO.txt logs
    /// into &lt;ModDLLFolder&gt;/GorillaPad/.
    /// </summary>
    public static class RoomInfoExporter
    {
        // Known badge cosmetic IDs required by GorillaPad spec
        private static readonly (string Id, string Label)[] SpecialBadgeIds = new[]
        {
            ("LBANI", "AA CREATOR"),
            ("LBADE", "FP CREATOR"),
            ("LBAGS", "ILLUSTRATOR")
        };

        // Session cache for PlayFab Account Creation Dates (PlayFabId -> YYYY-MM-DD)
        private static readonly Dictionary<string, string> _accountCreationCache =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> _accountCreationInFlight =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, Action<string, string>> _accountCreationCallbacks =
            new Dictionary<string, Action<string, string>>(StringComparer.OrdinalIgnoreCase);

        public static string LocalAccountCreationDate { get; private set; } = string.Empty;
        private static bool _localCreationFetchInFlight;

        private static readonly FieldInfo _vrRigVoiceAudioField =
            typeof(VRRig).GetField("voiceAudio", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        public static bool AreAllOtherPlayersMuted { get; private set; }

        public static void ResetMuteAllState()
        {
            AreAllOtherPlayersMuted = false;
        }

        public static void SetAllOtherPlayersMuted(bool mute)
        {
            AreAllOtherPlayersMuted = mute;

            try
            {
                List<GorillaPlayerScoreboardLine> lines = GorillaScoreboardTotalUpdater.allScoreboardLines;
                if (lines != null)
                {
                    for (int i = 0; i < lines.Count; i++)
                    {
                        GorillaPlayerScoreboardLine line = lines[i];
                        if (line == null || line.linePlayer == null || line.linePlayer.IsLocal)
                            continue;

                        bool lineMuted = line.muteButton != null
                            ? line.muteButton.isOn
                            : (line.playerVRRig != null && line.playerVRRig.muted);

                        if (lineMuted != mute)
                        {
                            try
                            {
                                line.PressButton(mute, GorillaPlayerLineButton.ButtonType.Mute);
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }

            try
            {
                IReadOnlyList<VRRig> rigs = VRRigCache.ActiveRigs;
                if (rigs != null)
                {
                    for (int i = 0; i < rigs.Count; i++)
                    {
                        VRRig rig = rigs[i];
                        if (rig == null || rig.isOfflineVRRig) continue;
                        try
                        {
                            if (rig.Creator != null && rig.Creator.IsLocal) continue;
                            rig.muted = mute;
                            if (_vrRigVoiceAudioField != null &&
                                _vrRigVoiceAudioField.GetValue(rig) is AudioSource voiceSrc &&
                                voiceSrc != null)
                            {
                                voiceSrc.mute = mute;
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        public static void EnsureLocalCreationDateFetched()
        {
            if (!string.IsNullOrEmpty(LocalAccountCreationDate) || _localCreationFetchInFlight)
                return;

            try
            {
                if (!PlayFabClientAPI.IsClientLoggedIn())
                    return;

                string localUid = PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.UserId : null;
                if (string.IsNullOrWhiteSpace(localUid))
                    return;

                localUid = localUid.Trim();
                if (_accountCreationCache.TryGetValue(localUid, out string existing) && existing.IndexOf('-') >= 0)
                {
                    LocalAccountCreationDate = existing;
                    return;
                }

                _localCreationFetchInFlight = true;
                _accountCreationInFlight.Add(localUid);

                PlayFabClientAPI.GetAccountInfo(
                    new GetAccountInfoRequest { PlayFabId = localUid },
                    result =>
                    {
                        _localCreationFetchInFlight = false;
                        _accountCreationInFlight.Remove(localUid);
                        string dateStr = string.Empty;
                        try
                        {
                            if (result?.AccountInfo != null && result.AccountInfo.Created != default)
                            {
                                dateStr = result.AccountInfo.Created.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                            }
                        }
                        catch { }

                        if (!string.IsNullOrEmpty(dateStr))
                        {
                            LocalAccountCreationDate = dateStr;
                            _accountCreationCache[localUid] = dateStr;
                            FriendsManager.SyncLocalCustomProperties(force: true);
                            if (_accountCreationCallbacks.TryGetValue(localUid, out Action<string, string> cb))
                            {
                                _accountCreationCallbacks.Remove(localUid);
                                cb?.Invoke(localUid, dateStr);
                            }
                        }
                    },
                    error =>
                    {
                        _localCreationFetchInFlight = false;
                        _accountCreationInFlight.Remove(localUid);
                    });
            }
            catch
            {
                _localCreationFetchInFlight = false;
            }
        }

        public static string GetOrFetchAccountCreationDate(PlayerCheckerData data, Action<string, string> onFetched = null)
        {
            if (data == null)
            {
                return "N/A";
            }

            Player p = data.PhotonPlayer;
            string uid = data.UserId;

            if (p != null && !p.IsLocal)
            {
                string propDate = FriendsManager.GetPlayerCreatedDate(p);
                if (!string.IsNullOrEmpty(propDate))
                {
                    if (!string.IsNullOrWhiteSpace(uid))
                    {
                        _accountCreationCache[uid.Trim()] = propDate;
                    }
                    return propDate;
                }

                if (FriendsManager.IsGorillaPadUser(p))
                {
                    return "Syncing...";
                }

                return "Private (Non-GorillaPad)";
            }

            // Local player: fetch real PlayFab account creation date via GetAccountInfo (only works for own PlayFabId)
            if (!string.IsNullOrEmpty(LocalAccountCreationDate))
            {
                return LocalAccountCreationDate;
            }

            if (string.IsNullOrWhiteSpace(uid) ||
                uid.Equals("HIDDEN / LOCAL", StringComparison.OrdinalIgnoreCase) ||
                uid.Equals("N/A", StringComparison.OrdinalIgnoreCase))
            {
                EnsureLocalCreationDateFetched();
                return !string.IsNullOrEmpty(LocalAccountCreationDate) ? LocalAccountCreationDate : "Loading...";
            }

            string cleanUid = uid.Trim();
            if (_accountCreationCache.TryGetValue(cleanUid, out string cached))
            {
                return cached;
            }

            if (onFetched != null)
            {
                _accountCreationCallbacks[cleanUid] = onFetched;
            }

            if (!PlayFabClientAPI.IsClientLoggedIn())
            {
                return "Unavailable";
            }

            EnsureLocalCreationDateFetched();
            return "Loading...";
        }

        /// <summary>
        /// Formats the top-center room header in exact specification:
        /// "ROOM : &lt;CODE&gt; [PUBLIC]" or "ROOM : &lt;CODE&gt; [PRIVATE]" or "NOT IN ROOM".
        /// </summary>
        public static string GetFormattedRoomHeader()
        {
            try
            {
                if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
                {
                    return "NOT IN ROOM";
                }

                string code = string.IsNullOrWhiteSpace(PhotonNetwork.CurrentRoom.Name)
                    ? "UNKNOWN"
                    : SanitizeText(PhotonNetwork.CurrentRoom.Name).ToUpperInvariant();

                bool isPublic = PhotonNetwork.CurrentRoom.IsVisible;
                string visibilityTag = isPublic ? "[PUBLIC]" : "[PRIVATE]";

                return $"ROOM : {code} {visibilityTag}";
            }
            catch
            {
                return "NOT IN ROOM";
            }
        }

        /// <summary>
        /// Parses the active Game Mode into clean uppercase keywords:
        /// INFECTION, CASUAL, HUNT, PAINTBRAWL, AMBUSH, GHOST, GUARDIAN, FREEZE TAG, etc.
        /// </summary>
        public static string GetActiveGameModeLabel()
        {
            try
            {
                if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null)
                {
                    return "OFFLINE / SOLO";
                }

                string rawMode = string.Empty;

                if (GorillaGameManager.instance != null)
                {
                    try
                    {
                        rawMode = GorillaGameManager.instance.GameModeName();
                    }
                    catch { }
                }

                if (PhotonNetwork.CurrentRoom.CustomProperties != null &&
                    PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue("gameMode", out object propVal) &&
                    propVal != null)
                {
                    string propString = propVal.ToString();
                    if (string.IsNullOrWhiteSpace(rawMode) || rawMode.Equals("NONE", StringComparison.OrdinalIgnoreCase))
                    {
                        rawMode = propString;
                    }
                    else
                    {
                        rawMode = $"{rawMode} {propString}";
                    }
                }

                return ParseCleanGameModeKeyword(rawMode);
            }
            catch
            {
                return "UNKNOWN";
            }
        }

        private static string ParseCleanGameModeKeyword(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "UNKNOWN";

            string upper = raw.ToUpperInvariant();

            if (upper.Contains("FREEZE")) return "FREEZE TAG";
            if (upper.Contains("GUARDIAN")) return "GUARDIAN";
            if (upper.Contains("GHOST")) return "GHOST";
            if (upper.Contains("AMBUSH")) return "AMBUSH";
            if (upper.Contains("PAINTBRAWL") || upper.Contains("BRAWL")) return "PAINTBRAWL";
            if (upper.Contains("HUNT")) return "HUNT";
            if (upper.Contains("CASUAL")) return "CASUAL";
            if (upper.Contains("INFECTION") || upper.Contains("TAG")) return "INFECTION";
            if (upper.Contains("MODDED")) return "MODDED";

            string cleaned = Regex.Replace(upper, @"[^A-Z0-9_ ]", " ").Trim();
            string[] tokens = cleaned.Split(new[] { '_', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length > 0)
            {
                return tokens[tokens.Length - 1];
            }

            return "STANDARD";
        }

        /// <summary>
        /// Returns the active list of Photon players in the room (capped at 20 for the UI grid).
        /// </summary>
        public static Player[] GetActiveRoomPlayers(int maxCount = 20)
        {
            try
            {
                if (!PhotonNetwork.InRoom || PhotonNetwork.PlayerList == null)
                {
                    return Array.Empty<Player>();
                }

                Player[] list = PhotonNetwork.PlayerList;
                if (list.Length <= maxCount)
                {
                    return list;
                }

                Player[] capped = new Player[maxCount];
                Array.Copy(list, capped, maxCount);
                return capped;
            }
            catch
            {
                return Array.Empty<Player>();
            }
        }

        /// <summary>
        /// Safely disconnects from the current room/lobby using NetworkSystem or PhotonNetwork fallback.
        /// </summary>
        public static void LeaveCurrentRoom()
        {
            ResetMuteAllState();
            try
            {
                if (NetworkSystem.Instance != null)
                {
                    NetworkSystem.Instance.ReturnToSinglePlayer();
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] NetworkSystem.ReturnToSinglePlayer fallback: {ex.Message}");
            }

            try
            {
                if (PhotonNetwork.InRoom)
                {
                    PhotonNetwork.Disconnect();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] PhotonNetwork.Disconnect error: {ex.Message}");
            }
        }

        /// <summary>
        /// Exports the current room &amp; player details to &lt;ModDLLFolder&gt;/GorillaPad/ROOM_CODE_&lt;CODE&gt;_INFO.txt.
        /// Contains the room header at the top and one line per player:
        /// Name: ... | UserID: ... | Color Code: R, G, B | Cosmetics: &lt;all owned cosmetic IDs&gt;
        /// </summary>
        public static bool SaveCurrentRoomInfoToFile(out string savedFilePath)
        {
            savedFilePath = string.Empty;
            try
            {
                string targetFolder = ConfigManager.GetStorageFolder();

                bool inRoom = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null;
                string rawRoomCode = inRoom && !string.IsNullOrWhiteSpace(PhotonNetwork.CurrentRoom.Name)
                    ? PhotonNetwork.CurrentRoom.Name.Trim()
                    : "SOLO";

                string safeCodeForFile = SanitizeFileNameToken(rawRoomCode);
                if (string.IsNullOrEmpty(safeCodeForFile))
                {
                    safeCodeForFile = "SOLO";
                }

                string timestampToken = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string fileName = $"ROOM_CODE_{safeCodeForFile}_INFO_{timestampToken}.txt";
                savedFilePath = Path.Combine(targetFolder, fileName);

                string roomHeader = GetFormattedRoomHeader();
                string visibility = !inRoom
                    ? "SOLO / OFFLINE"
                    : (PhotonNetwork.CurrentRoom.IsVisible ? "PUBLIC" : "PRIVATE");

                string gameMode = GetActiveGameModeLabel();
                Player[] players = GetActiveRoomPlayers(20);
                int totalPlayers = inRoom ? players.Length : 1;
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                StringBuilder sb = new StringBuilder(1024);
                sb.AppendLine(roomHeader);
                sb.AppendLine($"GorillaPad ({PluginInfo.DisplayVersion}) by {PluginInfo.Author} | Game Mode: {gameMode} | Visibility: {visibility} | Players: {totalPlayers} | Date: {timestamp}");
                sb.AppendLine("--------------------------------------------------------------------------------");

                if (inRoom && players.Length > 0)
                {
                    for (int i = 0; i < players.Length; i++)
                    {
                        PlayerCheckerData pData = InspectPlayer(players[i]);
                        sb.AppendLine($"Name: {pData.Name} | UserID: {pData.UserId} | Color Code: {pData.FormattedColorCode} | Cosmetics: {pData.AllOwnedCosmeticsCommaSeparated}");
                    }
                }
                else
                {
                    VRRig localRig = GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;
                    PlayerCheckerData localData = BuildData(PhotonNetwork.LocalPlayer, localRig);
                    sb.AppendLine($"Name: {localData.Name} | UserID: {localData.UserId} | Color Code: {localData.FormattedColorCode} | Cosmetics: {localData.AllOwnedCosmeticsCommaSeparated}");
                }

                File.WriteAllText(savedFilePath, sb.ToString(), Encoding.UTF8);
                Debug.Log($"[GorillaPad] Saved Room Info log to: {savedFilePath}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GorillaPad] Failed to save Room Info TXT file: {ex}");
                return false;
            }
        }

        // =====================================================================
        // Detailed Player Exporter (PLAYER_<NAME>_<CODE>_<DATE>.txt)
        // =====================================================================

        public static string FormatAdvancedBadges(PlayerCheckerData data)
        {
            if (data == null) return "NONE";
            string raw = data.Rig != null ? ExtractCosmeticsAllowedString(data.Rig) : data.AllOwnedCosmeticsCommaSeparated;
            if (string.IsNullOrEmpty(raw)) raw = data.AllOwnedCosmeticsCommaSeparated;
            if (string.IsNullOrEmpty(raw)) return "NONE";

            string upper = raw.ToUpperInvariant();
            List<string> found = new List<string>(3);
            if (upper.Contains("LBANI")) found.Add("AA Badge");
            if (upper.Contains("LBADE")) found.Add("FP Badge");
            if (upper.Contains("LBAGS")) found.Add("Illustrator");

            return found.Count > 0 ? string.Join(", ", found) : "NONE";
        }

        public static Dictionary<string, int> GetAccessoryCategoryCounts(PlayerCheckerData data)
        {
            var counts = new Dictionary<string, int>(12, StringComparer.Ordinal)
            {
                ["Tag"] = 0,
                ["Hat"] = 0,
                ["Shirt"] = 0,
                ["Badge"] = 0,
                ["Arms"] = 0,
                ["Paw"] = 0,
                ["Hoverboard"] = 0,
                ["Face"] = 0,
                ["Pants"] = 0,
                ["Chest"] = 0,
                ["Back"] = 0,
                ["Fur"] = 0
            };

            if (data == null) return counts;

            CosmeticsController controller = CosmeticsController.instance;
            if (controller == null || controller.allCosmeticsDict == null) return counts;

            string rawCosmetics = data.AllOwnedCosmeticsCommaSeparated;
            if ((string.IsNullOrEmpty(rawCosmetics) || rawCosmetics == "NONE") && data.Rig != null)
            {
                rawCosmetics = ExtractAllOwnedCosmeticIdsCommaSeparated(data.Rig);
            }
            if (string.IsNullOrEmpty(rawCosmetics) || rawCosmetics == "NONE") return counts;

            string[] tokens = rawCosmetics.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            HashSet<string> countedIds = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i].Trim();
                if (string.IsNullOrEmpty(token)) continue;

                CosmeticsController.CosmeticItem item;
                string canonicalKey = token;
                if (!controller.allCosmeticsDict.TryGetValue(token, out item))
                {
                    string withDot = token.EndsWith(".", StringComparison.Ordinal) ? token : token + ".";
                    string withoutDot = token.TrimEnd('.');
                    if (controller.allCosmeticsDict.TryGetValue(withDot, out item))
                    {
                        canonicalKey = withDot;
                    }
                    else if (controller.allCosmeticsDict.TryGetValue(withoutDot, out item))
                    {
                        canonicalKey = withoutDot;
                    }
                    else
                    {
                        continue;
                    }
                }

                if (!countedIds.Add(canonicalKey)) continue;

                switch (item.itemCategory)
                {
                    case CosmeticsController.CosmeticCategory.TagEffect:
                        counts["Tag"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Hat:
                        counts["Hat"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Shirt:
                        counts["Shirt"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Badge:
                        counts["Badge"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Arms:
                        counts["Arms"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Paw:
                        counts["Paw"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Hoverboard:
                        counts["Hoverboard"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Face:
                    case CosmeticsController.CosmeticCategory.Glasses:
                    case CosmeticsController.CosmeticCategory.Eyes:
                    case CosmeticsController.CosmeticCategory.Mouth:
                    case CosmeticsController.CosmeticCategory.Nose:
                    case CosmeticsController.CosmeticCategory.FacialHair:
                        counts["Face"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Pants:
                        counts["Pants"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Chest:
                        counts["Chest"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Back:
                        counts["Back"]++;
                        break;
                    case CosmeticsController.CosmeticCategory.Fur:
                        counts["Fur"]++;
                        break;
                }
            }

            return counts;
        }

        /// <summary>
        /// Exports a detailed player log inside GorillaPad/ named PLAYER_&lt;NAME&gt;_&lt;CODE&gt;_&lt;DATE&gt;.txt.
        /// </summary>
        public static bool SavePlayerInfoToFile(PlayerCheckerData data, out string savedFilePath)
        {
            savedFilePath = string.Empty;
            if (data == null) return false;

            try
            {
                string targetFolder = ConfigManager.GetStorageFolder();
                bool inRoom = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null;
                string rawRoomCode = inRoom && !string.IsNullOrWhiteSpace(PhotonNetwork.CurrentRoom.Name)
                    ? PhotonNetwork.CurrentRoom.Name.Trim()
                    : "SOLO";

                string safePlayerName = SanitizeFileNameToken(data.Name);
                if (string.IsNullOrEmpty(safePlayerName)) safePlayerName = "MONKE";

                string safeRoomCode = SanitizeFileNameToken(rawRoomCode);
                if (string.IsNullOrEmpty(safeRoomCode)) safeRoomCode = "SOLO";

                string dateToken = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string fileName = $"PLAYER_{safePlayerName}_{safeRoomCode}_{dateToken}.txt";
                savedFilePath = Path.Combine(targetFolder, fileName);

                Dictionary<string, int> accessoryCounts = GetAccessoryCategoryCounts(data);
                string advBadges = FormatAdvancedBadges(data);

                StringBuilder sb = new StringBuilder(1024);
                sb.AppendLine("================================================================================");
                sb.AppendLine($"GorillaPad ({PluginInfo.DisplayVersion}) by {PluginInfo.Author} - Player Information Log");
                sb.AppendLine("================================================================================");
                sb.AppendLine($"Current Name : {data.Name}");
                sb.AppendLine($"UserID       : {data.UserId}");
                string exportCreatedDate = GetOrFetchAccountCreationDate(data);
                if (!string.IsNullOrEmpty(exportCreatedDate))
                {
                    sb.AppendLine($"Created      : {exportCreatedDate}");
                }
                sb.AppendLine($"Room Code    : {rawRoomCode}");
                sb.AppendLine($"Color Code   : {data.FormattedColorCode}");
                if (!string.IsNullOrEmpty(data.Pronouns))
                {
                    sb.AppendLine($"Pronouns     : {data.Pronouns}");
                }
                sb.AppendLine($"CC Badges    : {advBadges} ({data.AvailableBadges})");
                sb.AppendLine($"Saved At     : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine("--------------------------------------------------------------------------------");
                sb.AppendLine("Accessories Breakdown (12 Wardrobe Categories):");
                sb.AppendLine($"  Tag       : {accessoryCounts["Tag"]} | Hat  : {accessoryCounts["Hat"]} | Shirt: {accessoryCounts["Shirt"]} | Badge: {accessoryCounts["Badge"]} | Arms: {accessoryCounts["Arms"]} | Paw: {accessoryCounts["Paw"]}");
                sb.AppendLine($"  Hoverboard: {accessoryCounts["Hoverboard"]} | Face : {accessoryCounts["Face"]} | Pants: {accessoryCounts["Pants"]} | Chest: {accessoryCounts["Chest"]} | Back: {accessoryCounts["Back"]} | Fur: {accessoryCounts["Fur"]}");
                sb.AppendLine("--------------------------------------------------------------------------------");
                sb.AppendLine($"Owned Cosmetics: {data.AllOwnedCosmeticsCommaSeparated}");
                sb.AppendLine("================================================================================");

                File.WriteAllText(savedFilePath, sb.ToString(), Encoding.UTF8);
                Debug.Log($"[GorillaPad] Saved Player Info log to: {savedFilePath}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GorillaPad] Failed to save Player Info TXT file: {ex}");
                return false;
            }
        }

        public static bool HasContentCreatorBadge(VRRig rig)
        {
            if (rig == null) return false;
            string badges = FormatDetectedBadges(ExtractCosmeticsAllowedString(rig));
            return !string.Equals(badges, "NONE", StringComparison.OrdinalIgnoreCase);
        }

        private static string SanitizeFileNameToken(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "SOLO";

            string stripped = Regex.Replace(raw, "<.*?>", string.Empty).Trim();
            char[] invalidChars = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder(stripped.Length);

            for (int i = 0; i < stripped.Length; i++)
            {
                char c = stripped[i];
                if (char.IsControl(c) || Array.IndexOf(invalidChars, c) >= 0 || char.IsWhiteSpace(c))
                {
                    continue;
                }
                sb.Append(char.ToUpperInvariant(c));
            }

            return sb.ToString();
        }

        public static PlayerCheckerData InspectPlayer(Player photonPlayer)
        {
            if (photonPlayer == null)
            {
                return CreateEmptyData();
            }

            VRRig matchingRig = FindVRRigForPhotonPlayer(photonPlayer);
            return BuildData(photonPlayer, matchingRig);
        }

        public static PlayerCheckerData InspectVRRig(VRRig rig)
        {
            if (rig == null)
            {
                return CreateEmptyData();
            }

            Player matchingPlayer = FindPhotonPlayerForVRRig(rig);
            return BuildData(matchingPlayer, rig);
        }

        private static PlayerCheckerData BuildData(Player photonPlayer, VRRig rig)
        {
            PlayerCheckerData data = new PlayerCheckerData
            {
                Rig = rig,
                PhotonPlayer = photonPlayer
            };

            string rawName = null;
            if (photonPlayer != null && !string.IsNullOrWhiteSpace(photonPlayer.NickName))
            {
                rawName = photonPlayer.NickName;
            }
            else if (rig != null)
            {
                rawName = TryGetRigPlayerName(rig);
            }

            data.Name = SanitizeText(string.IsNullOrWhiteSpace(rawName) ? "MONKE" : rawName);

            string rawUserId = null;
            if (photonPlayer != null && !string.IsNullOrWhiteSpace(photonPlayer.UserId))
            {
                rawUserId = photonPlayer.UserId;
            }
            else if (rig != null)
            {
                rawUserId = TryGetRigUserId(rig);
            }

            data.UserId = string.IsNullOrWhiteSpace(rawUserId) ? "HIDDEN / LOCAL" : rawUserId.Trim();

            Color furColor = ExtractRigColor(rig);
            data.RawColor = new Color(furColor.r, furColor.g, furColor.b, 1f);
            data.ColorR = ConvertFloatToGorillaColorStep(furColor.r);
            data.ColorG = ConvertFloatToGorillaColorStep(furColor.g);
            data.ColorB = ConvertFloatToGorillaColorStep(furColor.b);

            string cosmeticsStr = ExtractCosmeticsAllowedString(rig);
            data.AvailableBadges = FormatDetectedBadges(cosmeticsStr);
            data.AllOwnedCosmeticsCommaSeparated = ExtractAllOwnedCosmeticIdsCommaSeparated(rig, cosmeticsStr);
            data.Pronouns = FriendsManager.GetPlayerPronouns(photonPlayer);

            return data;
        }

        public static int ConvertFloatToGorillaColorStep(float channel)
        {
            float clamped = Mathf.Clamp01(channel);
            return Mathf.Clamp(Mathf.RoundToInt(clamped * 9f), 0, 9);
        }

        public static string FormatDetectedBadges(string concatStringOfCosmeticsAllowed)
        {
            if (string.IsNullOrEmpty(concatStringOfCosmeticsAllowed))
            {
                return "NONE";
            }

            List<string> detected = new List<string>(3);
            string upper = concatStringOfCosmeticsAllowed.ToUpperInvariant();

            for (int i = 0; i < SpecialBadgeIds.Length; i++)
            {
                if (upper.Contains(SpecialBadgeIds[i].Id))
                {
                    detected.Add(SpecialBadgeIds[i].Label);
                }
            }

            return detected.Count > 0 ? string.Join(" / ", detected) : "NONE";
        }

        public static string ExtractAllOwnedCosmeticIdsCommaSeparated(VRRig rig, string preExtractedRawString = null)
        {
            List<string> uniqueIds = new List<string>(32);
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddCosmeticIdToken(string candidate)
            {
                if (string.IsNullOrWhiteSpace(candidate)) return;
                string trimmed = candidate.Trim();
                if (trimmed.Length < 2 || trimmed.Equals("NOTHING", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("NONE", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.Equals("null", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (seen.Add(trimmed))
                {
                    uniqueIds.Add(trimmed);
                }
            }

            if (rig != null)
            {
                BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                try
                {
                    FieldInfo ownedField = typeof(VRRig).GetField("_playerOwnedCosmetics", flags);
                    if (ownedField != null && ownedField.GetValue(rig) is IEnumerable<string> ownedSet)
                    {
                        foreach (string item in ownedSet)
                        {
                            AddCosmeticIdToken(item);
                        }
                    }
                }
                catch { }

                try
                {
                    FieldInfo activeField = typeof(VRRig).GetField("activeCosmetics", flags);
                    if (activeField != null && activeField.GetValue(rig) is IEnumerable activeList)
                    {
                        foreach (object obj in activeList)
                        {
                            if (obj != null) AddCosmeticIdToken(obj.ToString());
                        }
                    }
                }
                catch { }
            }

            string raw = preExtractedRawString ?? ExtractCosmeticsAllowedString(rig);
            if (!string.IsNullOrWhiteSpace(raw))
            {
                string[] parts = raw.Split(new[] { ',', ' ', '\t', '\r', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    string part = parts[i].Trim();
                    if (part.Length > 10 && part.Contains("."))
                    {
                        string[] dotTokens = part.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
                        for (int d = 0; d < dotTokens.Length; d++)
                        {
                            AddCosmeticIdToken(dotTokens[d] + ".");
                        }
                    }
                    else
                    {
                        AddCosmeticIdToken(part);
                    }
                }
            }

            return uniqueIds.Count > 0 ? string.Join(", ", uniqueIds) : "NONE";
        }

        public static Color ExtractRigColor(VRRig rig)
        {
            if (rig == null)
            {
                return new Color(0.25f, 0.85f, 0.15f, 1f);
            }

            try
            {
                Color c = rig.playerColor;
                if (c.a > 0.01f || c.r > 0f || c.g > 0f || c.b > 0f)
                {
                    return new Color(c.r, c.g, c.b, 1f);
                }
            }
            catch { }

            try
            {
                if (rig.mainSkin != null && rig.mainSkin.material != null)
                {
                    Color matColor = rig.mainSkin.material.color;
                    return new Color(matColor.r, matColor.g, matColor.b, 1f);
                }
            }
            catch { }

            return new Color(0.25f, 0.85f, 0.15f, 1f);
        }

        private static string ExtractCosmeticsAllowedString(VRRig rig)
        {
            if (rig == null) return string.Empty;

            StringBuilder combined = new StringBuilder();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            try
            {
                FieldInfo fi = typeof(VRRig).GetField("concatStringOfCosmeticsAllowed", flags);
                if (fi != null && fi.GetValue(rig) is string val && !string.IsNullOrEmpty(val))
                {
                    combined.Append(val).Append(' ');
                }

                PropertyInfo pi = typeof(VRRig).GetProperty("concatStringOfCosmeticsAllowed", flags);
                if (pi != null && pi.GetValue(rig) is string pVal && !string.IsNullOrEmpty(pVal))
                {
                    combined.Append(pVal).Append(' ');
                }
            }
            catch { }

            try
            {
                FieldInfo ownedField = typeof(VRRig).GetField("_playerOwnedCosmetics", flags);
                if (ownedField != null && ownedField.GetValue(rig) is IEnumerable<string> ownedSet)
                {
                    foreach (string item in ownedSet)
                    {
                        if (!string.IsNullOrEmpty(item))
                        {
                            combined.Append(item).Append(' ');
                        }
                    }
                }
            }
            catch { }

            try
            {
                FieldInfo rawField = typeof(VRRig).GetField("rawCosmeticString", flags) ?? typeof(VRRig).GetField("tempString", flags);
                if (rawField != null && rawField.GetValue(rig) is string rVal && !string.IsNullOrEmpty(rVal))
                {
                    combined.Append(rVal).Append(' ');
                }
            }
            catch { }

            try
            {
                for (int i = 0; i < SpecialBadgeIds.Length; i++)
                {
                    string badgeId = SpecialBadgeIds[i].Id;
                    if (rig.IsItemAllowed(badgeId))
                    {
                        combined.Append(badgeId).Append(' ');
                    }
                }
            }
            catch { }

            return combined.ToString();
        }

        public static VRRig FindVRRigForPhotonPlayer(Player targetPlayer)
        {
            if (targetPlayer == null) return null;

            try
            {
                if (targetPlayer.IsLocal && GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null)
                {
                    return GorillaTagger.Instance.offlineVRRig;
                }

                IReadOnlyList<VRRig> activeRigs = VRRigCache.ActiveRigs;
                if (activeRigs != null)
                {
                    for (int i = 0; i < activeRigs.Count; i++)
                    {
                        VRRig rig = activeRigs[i];
                        if (rig == null) continue;

                        Player rigOwner = FindPhotonPlayerForVRRig(rig);
                        if (rigOwner != null)
                        {
                            if (rigOwner.ActorNumber == targetPlayer.ActorNumber ||
                                (!string.IsNullOrEmpty(targetPlayer.UserId) && rigOwner.UserId == targetPlayer.UserId))
                            {
                                return rig;
                            }
                        }

                        string rigName = TryGetRigPlayerName(rig);
                        if (!string.IsNullOrEmpty(rigName) &&
                            !string.IsNullOrEmpty(targetPlayer.NickName) &&
                            string.Equals(SanitizeText(rigName), SanitizeText(targetPlayer.NickName), StringComparison.OrdinalIgnoreCase))
                        {
                            return rig;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] FindVRRigForPhotonPlayer warning: {ex.Message}");
            }

            return null;
        }

        public static Player FindPhotonPlayerForVRRig(VRRig rig)
        {
            if (rig == null) return null;

            try
            {
                if (GorillaTagger.Instance != null && rig == GorillaTagger.Instance.offlineVRRig)
                {
                    return PhotonNetwork.LocalPlayer;
                }

                NetPlayer np = rig.Creator;
                if (np != null)
                {
                    Player refPlayer = np.GetPlayerRef();
                    if (refPlayer != null)
                    {
                        return refPlayer;
                    }

                    if (PhotonNetwork.CurrentRoom != null && np.ActorNumber > 0)
                    {
                        Player byActor = PhotonNetwork.CurrentRoom.GetPlayer(np.ActorNumber);
                        if (byActor != null) return byActor;
                    }
                }

                PhotonView pv = rig.GetComponent<PhotonView>();
                if (pv != null && pv.Owner != null)
                {
                    return pv.Owner;
                }
            }
            catch { }

            return null;
        }

        public static void FillActiveSceneVRRigs(List<VRRig> buffer)
        {
            if (buffer == null) return;
            buffer.Clear();

            try
            {
                IReadOnlyList<VRRig> activeRigs = VRRigCache.ActiveRigs;
                if (activeRigs != null)
                {
                    for (int i = 0; i < activeRigs.Count; i++)
                    {
                        VRRig r = activeRigs[i];
                        if (r != null)
                        {
                            buffer.Add(r);
                        }
                    }
                }
            }
            catch { }

            try
            {
                if (GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null)
                {
                    VRRig offlineRig = GorillaTagger.Instance.offlineVRRig;
                    if (!buffer.Contains(offlineRig))
                    {
                        buffer.Add(offlineRig);
                    }
                }
            }
            catch { }
        }

        public static List<VRRig> GetAllSceneVRRigs()
        {
            List<VRRig> results = new List<VRRig>(20);
            FillActiveSceneVRRigs(results);
            return results;
        }

        private static string TryGetRigPlayerName(VRRig rig)
        {
            if (rig == null) return null;
            try
            {
                if (rig.playerText1 != null && !string.IsNullOrWhiteSpace(rig.playerText1.text))
                {
                    return rig.playerText1.text;
                }
                if (!string.IsNullOrWhiteSpace(rig.playerNameVisible))
                {
                    return rig.playerNameVisible;
                }
            }
            catch { }

            return null;
        }

        private static string TryGetRigUserId(VRRig rig)
        {
            if (rig == null) return null;
            try
            {
                NetPlayer np = rig.Creator;
                if (np != null && !string.IsNullOrWhiteSpace(np.UserId))
                {
                    return np.UserId;
                }
            }
            catch { }

            return null;
        }

        public static string SanitizeText(string input, int maxLength = 16)
        {
            if (string.IsNullOrWhiteSpace(input))
                return "MONKE";

            string stripped = Regex.Replace(input, "<.*?>", string.Empty).Trim();
            StringBuilder sb = new StringBuilder(stripped.Length);
            for (int i = 0; i < stripped.Length; i++)
            {
                char c = stripped[i];
                if (!char.IsControl(c))
                {
                    sb.Append(c);
                }
            }

            string clean = sb.ToString().Trim();
            if (string.IsNullOrEmpty(clean))
                return "MONKE";

            return clean.Length > maxLength ? clean.Substring(0, maxLength) : clean;
        }

        private static PlayerCheckerData CreateEmptyData()
        {
            return new PlayerCheckerData
            {
                Name = "NO PLAYER",
                UserId = "N/A",
                ColorR = 0,
                ColorG = 0,
                ColorB = 0,
                RawColor = new Color(0.2f, 0.22f, 0.27f, 1f),
                AvailableBadges = "NONE",
                AllOwnedCosmeticsCommaSeparated = "NONE"
            };
        }
    }
}
