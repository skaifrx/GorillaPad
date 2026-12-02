using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace GorillaPad
{
    public struct FriendEntry
    {
        public string UserId;
        public string LastKnownName;
    }

    public struct FriendRequestEntry
    {
        public string UserId;
        public string Name;
        public int ActorNumber;
    }

    /// <summary>
    /// Manages GorillaPad same-room handshake (GorillaPad_User / GorillaPad_Pronouns),
    /// Photon RaiseEvent friend requests, 4-note notification chime triggers,
    /// and persistent friend storage in GorillaPad/friends.txt.
    /// </summary>
    public class FriendsManager : MonoBehaviour, IInRoomCallbacks, IOnEventCallback
    {
        public static FriendsManager Instance { get; private set; }

        public const string PropGorillaPadUser = "GorillaPad_User";
        public const string PropGorillaPadPronouns = "GorillaPad_Pronouns";
        public const string PropGorillaPadCreated = "GorillaPad_Created";
        public const byte FriendEventCode = 183;
        private const string FriendEventMagic = "GPAD_FRND";

        private const byte OpSendRequest = 1;
        private const byte OpCancelRequest = 2;
        private const byte OpAcceptRequest = 3;
        private const byte OpDeclineRequest = 4;

        private static readonly object _fileLock = new object();
        private static readonly List<FriendEntry> _friends = new List<FriendEntry>();
        private static readonly List<FriendRequestEntry> _incomingRequests = new List<FriendRequestEntry>();
        private static readonly List<FriendRequestEntry> _outgoingRequests = new List<FriendRequestEntry>();
        private static bool _loaded;

        public static event Action OnFriendsStateChanged;
        public static event Action<string, string> OnFriendRequestReceived;
        public static event Action<string, string> OnFriendRequestAccepted;
        public static event Action<Player> OnPlayerCustomPropsUpdated;

        private bool _wasInRoom;
        private string _lastRoomName = string.Empty;
        private float _propSyncPollTimer;

        private void Awake()
        {
            Instance = this;
            Load();
        }

        private void OnEnable()
        {
            try { PhotonNetwork.AddCallbackTarget(this); } catch { }
        }

        private void OnDisable()
        {
            try { PhotonNetwork.RemoveCallbackTarget(this); } catch { }
        }

        private void Update()
        {
            bool inRoomNow = false;
            string roomNameNow = string.Empty;
            try
            {
                inRoomNow = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null;
                if (inRoomNow)
                {
                    roomNameNow = PhotonNetwork.CurrentRoom.Name ?? string.Empty;
                }
            }
            catch { }

            if (!inRoomNow)
            {
                if (_wasInRoom)
                {
                    _wasInRoom = false;
                    _lastRoomName = string.Empty;
                    RoomInfoExporter.ResetMuteAllState();
                    ClearSessionRequests();
                }
                return;
            }

            if (!_wasInRoom || !string.Equals(_lastRoomName, roomNameNow, StringComparison.Ordinal))
            {
                _wasInRoom = true;
                _lastRoomName = roomNameNow;
                ClearSessionRequests();
                SyncLocalCustomProperties(force: true);
                RefreshFriendsLastKnownNamesFromRoom();
            }

            _propSyncPollTimer -= Time.unscaledDeltaTime;
            if (_propSyncPollTimer <= 0f)
            {
                _propSyncPollTimer = 2.0f;
                SyncLocalCustomProperties(force: false);
            }
        }

        public static string GetFriendsFilePath()
        {
            return Path.Combine(ConfigManager.GetStorageFolder(), "friends.txt");
        }

        public static void Load()
        {
            lock (_fileLock)
            {
                if (_loaded) return;
                _loaded = true;
                _friends.Clear();

                try
                {
                    string path = GetFriendsFilePath();
                    if (!File.Exists(path)) return;

                    string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i]?.Trim();
                        if (string.IsNullOrEmpty(line) || line.StartsWith("#") || line.StartsWith("//"))
                            continue;

                        int sep = line.IndexOf('|');
                        if (sep <= 0) continue;

                        string uid = line.Substring(0, sep).Trim();
                        string name = line.Substring(sep + 1).Trim();
                        if (string.IsNullOrEmpty(uid)) continue;

                        if (!ContainsUserId(_friends, uid))
                        {
                            _friends.Add(new FriendEntry
                            {
                                UserId = uid,
                                LastKnownName = string.IsNullOrWhiteSpace(name) ? "MONKE" : name
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GorillaPad] Failed to load friends.txt: {ex.Message}");
                }
            }
        }

        private static void Save()
        {
            lock (_fileLock)
            {
                try
                {
                    string path = GetFriendsFilePath();
                    StringBuilder sb = new StringBuilder(512);
                    sb.AppendLine("# GorillaPad Friends List (UserID|LastKnownName)");
                    for (int i = 0; i < _friends.Count; i++)
                    {
                        FriendEntry f = _friends[i];
                        if (string.IsNullOrWhiteSpace(f.UserId)) continue;
                        string safeName = (f.LastKnownName ?? "MONKE").Replace("|", "/").Trim();
                        if (string.IsNullOrEmpty(safeName)) safeName = "MONKE";
                        sb.AppendLine($"{f.UserId.Trim()}|{safeName}");
                    }
                    File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GorillaPad] Failed to save friends.txt: {ex.Message}");
                }
            }
        }

        public static List<FriendEntry> GetFriendsSnapshot()
        {
            Load();
            lock (_fileLock)
            {
                return new List<FriendEntry>(_friends);
            }
        }

        public static List<FriendRequestEntry> GetIncomingRequestsSnapshot()
        {
            lock (_fileLock)
            {
                return new List<FriendRequestEntry>(_incomingRequests);
            }
        }

        public static List<FriendRequestEntry> GetOutgoingRequestsSnapshot()
        {
            lock (_fileLock)
            {
                return new List<FriendRequestEntry>(_outgoingRequests);
            }
        }

        public static int IncomingCount
        {
            get { lock (_fileLock) { return _incomingRequests.Count; } }
        }

        public static int OutgoingCount
        {
            get { lock (_fileLock) { return _outgoingRequests.Count; } }
        }

        public static bool IsFriend(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return false;
            Load();
            lock (_fileLock)
            {
                return ContainsUserId(_friends, userId.Trim());
            }
        }

        public static bool HasIncomingRequest(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return false;
            lock (_fileLock)
            {
                return IndexOfRequest(_incomingRequests, userId.Trim()) >= 0;
            }
        }

        public static bool HasOutgoingRequest(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return false;
            lock (_fileLock)
            {
                return IndexOfRequest(_outgoingRequests, userId.Trim()) >= 0;
            }
        }

        public static bool IsGorillaPadUser(Player player)
        {
            if (player == null) return false;
            if (player.IsLocal) return true;

            try
            {
                if (player.CustomProperties != null &&
                    player.CustomProperties.TryGetValue(PropGorillaPadUser, out object val) &&
                    val is bool flag)
                {
                    return flag;
                }
            }
            catch { }

            return false;
        }

        public static string GetPlayerPronouns(Player player)
        {
            if (player == null) return string.Empty;

            if (player.IsLocal)
            {
                return ConfigManager.GetNormalizedPronounsOrEmpty();
            }

            try
            {
                if (player.CustomProperties != null &&
                    player.CustomProperties.TryGetValue(PropGorillaPadPronouns, out object val) &&
                    val is string raw &&
                    !string.IsNullOrWhiteSpace(raw))
                {
                    string cleaned = RoomInfoExporter.SanitizeText(raw, 24).ToUpperInvariant();
                    if (string.IsNullOrWhiteSpace(cleaned) || cleaned == "NONE")
                    {
                        return string.Empty;
                    }
                    return cleaned;
                }
            }
            catch { }

            return string.Empty;
        }

        public static string GetPlayerCreatedDate(Player player)
        {
            if (player == null) return string.Empty;
            if (player.IsLocal) return RoomInfoExporter.LocalAccountCreationDate;

            try
            {
                if (player.CustomProperties != null &&
                    player.CustomProperties.TryGetValue(PropGorillaPadCreated, out object val) &&
                    val is string raw &&
                    !string.IsNullOrWhiteSpace(raw))
                {
                    string cleaned = RoomInfoExporter.SanitizeText(raw, 16);
                    if (!string.IsNullOrWhiteSpace(cleaned) && !cleaned.Equals("NONE", StringComparison.OrdinalIgnoreCase))
                    {
                        return cleaned;
                    }
                }
            }
            catch { }

            return string.Empty;
        }

        public static void SyncLocalCustomProperties(bool force = false)
        {
            try
            {
                if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null)
                    return;

                RoomInfoExporter.EnsureLocalCreationDateFetched();
                string desiredPronouns = ConfigManager.GetNormalizedPronounsOrEmpty();
                string desiredCreated = RoomInfoExporter.LocalAccountCreationDate ?? string.Empty;
                Hashtable currentProps = PhotonNetwork.LocalPlayer.CustomProperties;

                bool needsUserFlag = force || currentProps == null ||
                    !currentProps.TryGetValue(PropGorillaPadUser, out object userObj) ||
                    !(userObj is bool userFlag) || !userFlag;

                bool needsPronouns = force || currentProps == null ||
                    !currentProps.TryGetValue(PropGorillaPadPronouns, out object pronObj) ||
                    !string.Equals(pronObj as string ?? string.Empty, desiredPronouns, StringComparison.Ordinal);

                bool needsCreated = !string.IsNullOrEmpty(desiredCreated) && (force || currentProps == null ||
                    !currentProps.TryGetValue(PropGorillaPadCreated, out object createdObj) ||
                    !string.Equals(createdObj as string ?? string.Empty, desiredCreated, StringComparison.Ordinal));

                if (!needsUserFlag && !needsPronouns && !needsCreated)
                    return;

                Hashtable update = new Hashtable
                {
                    { PropGorillaPadUser, true },
                    { PropGorillaPadPronouns, desiredPronouns }
                };
                if (!string.IsNullOrEmpty(desiredCreated))
                {
                    update[PropGorillaPadCreated] = desiredCreated;
                }
                PhotonNetwork.LocalPlayer.SetCustomProperties(update);
            }
            catch { }
        }

        public static bool SendFriendRequest(Player targetPlayer)
        {
            if (!PhotonNetwork.InRoom || targetPlayer == null || targetPlayer.IsLocal)
                return false;

            string uid = targetPlayer.UserId?.Trim();
            if (string.IsNullOrWhiteSpace(uid)) return false;
            if (IsFriend(uid)) return false;

            if (HasIncomingRequest(uid))
            {
                return AcceptIncomingRequest(uid);
            }

            if (HasOutgoingRequest(uid)) return false;
            if (!IsGorillaPadUser(targetPlayer)) return false;

            string targetName = RoomInfoExporter.SanitizeText(targetPlayer.NickName, 20);
            if (!SendFriendEventToActor(targetPlayer.ActorNumber, OpSendRequest))
                return false;

            lock (_fileLock)
            {
                if (IndexOfRequest(_outgoingRequests, uid) < 0)
                {
                    _outgoingRequests.Add(new FriendRequestEntry
                    {
                        UserId = uid,
                        Name = targetName,
                        ActorNumber = targetPlayer.ActorNumber
                    });
                }
            }

            OnFriendsStateChanged?.Invoke();
            return true;
        }

        public static bool CancelOutgoingRequest(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return false;
            string uid = userId.Trim();

            int actorNumber = -1;
            bool removed = false;
            lock (_fileLock)
            {
                int idx = IndexOfRequest(_outgoingRequests, uid);
                if (idx >= 0)
                {
                    actorNumber = _outgoingRequests[idx].ActorNumber;
                    _outgoingRequests.RemoveAt(idx);
                    removed = true;
                }
            }

            Player roomPlayer = FindRoomPlayerByUserId(uid);
            if (roomPlayer != null) actorNumber = roomPlayer.ActorNumber;

            if (actorNumber > 0 && PhotonNetwork.InRoom)
            {
                SendFriendEventToActor(actorNumber, OpCancelRequest);
            }

            if (removed)
            {
                OnFriendsStateChanged?.Invoke();
            }
            return removed;
        }

        public static bool AcceptIncomingRequest(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return false;
            string uid = userId.Trim();

            string bestName = "MONKE";
            int actorNumber = -1;
            bool found = false;

            lock (_fileLock)
            {
                int idx = IndexOfRequest(_incomingRequests, uid);
                if (idx >= 0)
                {
                    bestName = _incomingRequests[idx].Name;
                    actorNumber = _incomingRequests[idx].ActorNumber;
                    _incomingRequests.RemoveAt(idx);
                    found = true;
                }

                int outIdx = IndexOfRequest(_outgoingRequests, uid);
                if (outIdx >= 0)
                {
                    _outgoingRequests.RemoveAt(outIdx);
                }
            }

            if (!found) return false;

            Player roomPlayer = FindRoomPlayerByUserId(uid);
            if (roomPlayer != null)
            {
                actorNumber = roomPlayer.ActorNumber;
                if (!string.IsNullOrWhiteSpace(roomPlayer.NickName))
                {
                    bestName = RoomInfoExporter.SanitizeText(roomPlayer.NickName, 20);
                }
            }

            AddOrUpdateFriend(uid, bestName);

            if (actorNumber > 0 && PhotonNetwork.InRoom)
            {
                SendFriendEventToActor(actorNumber, OpAcceptRequest);
            }

            OnFriendRequestAccepted?.Invoke(uid, bestName);
            OnFriendsStateChanged?.Invoke();
            return true;
        }

        public static bool DeclineIncomingRequest(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return false;
            string uid = userId.Trim();

            int actorNumber = -1;
            bool removed = false;
            lock (_fileLock)
            {
                int idx = IndexOfRequest(_incomingRequests, uid);
                if (idx >= 0)
                {
                    actorNumber = _incomingRequests[idx].ActorNumber;
                    _incomingRequests.RemoveAt(idx);
                    removed = true;
                }
            }

            Player roomPlayer = FindRoomPlayerByUserId(uid);
            if (roomPlayer != null) actorNumber = roomPlayer.ActorNumber;

            if (actorNumber > 0 && PhotonNetwork.InRoom)
            {
                SendFriendEventToActor(actorNumber, OpDeclineRequest);
            }

            if (removed)
            {
                OnFriendsStateChanged?.Invoke();
            }
            return removed;
        }

        public static void RemoveFriend(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return;
            string uid = userId.Trim();

            bool changed = false;
            Load();
            lock (_fileLock)
            {
                int removed = _friends.RemoveAll(f => string.Equals(f.UserId, uid, StringComparison.OrdinalIgnoreCase));
                int inRemoved = _incomingRequests.RemoveAll(r => string.Equals(r.UserId, uid, StringComparison.OrdinalIgnoreCase));
                int outRemoved = _outgoingRequests.RemoveAll(r => string.Equals(r.UserId, uid, StringComparison.OrdinalIgnoreCase));
                changed = removed > 0 || inRemoved > 0 || outRemoved > 0;
            }

            if (changed)
            {
                Save();
                OnFriendsStateChanged?.Invoke();
            }
        }

        public static void UpdateFriendNameIfChanged(string userId, string rawNickname)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(rawNickname))
                return;

            string uid = userId.Trim();
            string cleanName = RoomInfoExporter.SanitizeText(rawNickname, 20);
            if (string.IsNullOrWhiteSpace(cleanName)) return;

            bool updated = false;
            Load();
            lock (_fileLock)
            {
                for (int i = 0; i < _friends.Count; i++)
                {
                    if (string.Equals(_friends[i].UserId, uid, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.Equals(_friends[i].LastKnownName, cleanName, StringComparison.Ordinal))
                        {
                            _friends[i] = new FriendEntry
                            {
                                UserId = _friends[i].UserId,
                                LastKnownName = cleanName
                            };
                            updated = true;
                        }
                        break;
                    }
                }
            }

            if (updated)
            {
                Save();
                OnFriendsStateChanged?.Invoke();
            }
        }

        public static Player FindRoomPlayerByUserId(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId) || !PhotonNetwork.InRoom) return null;

            try
            {
                Player[] players = PhotonNetwork.PlayerList;
                if (players == null) return null;

                for (int i = 0; i < players.Length; i++)
                {
                    Player p = players[i];
                    if (p != null && !string.IsNullOrWhiteSpace(p.UserId) &&
                        string.Equals(p.UserId.Trim(), userId.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        return p;
                    }
                }
            }
            catch { }

            return null;
        }

        private static void AddOrUpdateFriend(string userId, string name)
        {
            Load();
            string cleanName = string.IsNullOrWhiteSpace(name) ? "MONKE" : name.Replace("|", "/").Trim();
            lock (_fileLock)
            {
                for (int i = 0; i < _friends.Count; i++)
                {
                    if (string.Equals(_friends[i].UserId, userId, StringComparison.OrdinalIgnoreCase))
                    {
                        _friends[i] = new FriendEntry { UserId = userId, LastKnownName = cleanName };
                        goto SaveNow;
                    }
                }

                _friends.Add(new FriendEntry { UserId = userId, LastKnownName = cleanName });
            }

        SaveNow:
            Save();
        }

        private static bool SendFriendEventToActor(int targetActorNumber, byte op)
        {
            try
            {
                if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null || targetActorNumber <= 0)
                    return false;

                string localUid = PhotonNetwork.LocalPlayer.UserId ?? string.Empty;
                string localName = RoomInfoExporter.SanitizeText(PhotonNetwork.LocalPlayer.NickName, 20);
                object[] payload = new object[] { FriendEventMagic, op, localUid, localName };

                RaiseEventOptions opts = new RaiseEventOptions
                {
                    TargetActors = new[] { targetActorNumber },
                    CachingOption = EventCaching.DoNotCache
                };

                return PhotonNetwork.RaiseEvent(FriendEventCode, payload, opts, SendOptions.SendReliable);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] Friend RaiseEvent warning: {ex.Message}");
                return false;
            }
        }

        public void OnEvent(EventData photonEvent)
        {
            if (photonEvent == null || photonEvent.Code != FriendEventCode)
                return;

            if (!(photonEvent.CustomData is object[] arr) || arr.Length < 2)
                return;

            if (!(arr[0] is string magic) || !string.Equals(magic, FriendEventMagic, StringComparison.Ordinal))
                return;

            if (!(arr[1] is byte op))
                return;

            Player senderPlayer = null;
            try
            {
                if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null && photonEvent.Sender > 0)
                {
                    senderPlayer = PhotonNetwork.CurrentRoom.GetPlayer(photonEvent.Sender);
                }
            }
            catch { }

            if (senderPlayer == null || senderPlayer.IsLocal || string.IsNullOrWhiteSpace(senderPlayer.UserId))
                return;

            string senderUid = senderPlayer.UserId.Trim();
            string senderName = RoomInfoExporter.SanitizeText(senderPlayer.NickName, 20);

            switch (op)
            {
                case OpSendRequest:
                {
                    if (IsFriend(senderUid))
                    {
                        UpdateFriendNameIfChanged(senderUid, senderName);
                        SendFriendEventToActor(senderPlayer.ActorNumber, OpAcceptRequest);
                        return;
                    }

                    bool hadOutgoing;
                    lock (_fileLock)
                    {
                        int outIdx = IndexOfRequest(_outgoingRequests, senderUid);
                        hadOutgoing = outIdx >= 0;
                        if (hadOutgoing)
                        {
                            _outgoingRequests.RemoveAt(outIdx);
                        }
                    }

                    if (hadOutgoing)
                    {
                        AddOrUpdateFriend(senderUid, senderName);
                        SendFriendEventToActor(senderPlayer.ActorNumber, OpAcceptRequest);
                        OnFriendRequestAccepted?.Invoke(senderUid, senderName);
                        OnFriendsStateChanged?.Invoke();
                        return;
                    }

                    bool addedIncoming = false;
                    lock (_fileLock)
                    {
                        int inIdx = IndexOfRequest(_incomingRequests, senderUid);
                        if (inIdx < 0)
                        {
                            _incomingRequests.Add(new FriendRequestEntry
                            {
                                UserId = senderUid,
                                Name = senderName,
                                ActorNumber = senderPlayer.ActorNumber
                            });
                            addedIncoming = true;
                        }
                        else
                        {
                            _incomingRequests[inIdx] = new FriendRequestEntry
                            {
                                UserId = senderUid,
                                Name = senderName,
                                ActorNumber = senderPlayer.ActorNumber
                            };
                        }
                    }

                    if (addedIncoming)
                    {
                        OnFriendRequestReceived?.Invoke(senderUid, senderName);
                    }
                    OnFriendsStateChanged?.Invoke();
                    break;
                }

                case OpCancelRequest:
                {
                    bool removed;
                    lock (_fileLock)
                    {
                        removed = _incomingRequests.RemoveAll(r => string.Equals(r.UserId, senderUid, StringComparison.OrdinalIgnoreCase)) > 0;
                    }
                    if (removed)
                    {
                        OnFriendsStateChanged?.Invoke();
                    }
                    break;
                }

                case OpAcceptRequest:
                {
                    lock (_fileLock)
                    {
                        _outgoingRequests.RemoveAll(r => string.Equals(r.UserId, senderUid, StringComparison.OrdinalIgnoreCase));
                        _incomingRequests.RemoveAll(r => string.Equals(r.UserId, senderUid, StringComparison.OrdinalIgnoreCase));
                    }
                    AddOrUpdateFriend(senderUid, senderName);
                    OnFriendRequestAccepted?.Invoke(senderUid, senderName);
                    OnFriendsStateChanged?.Invoke();
                    break;
                }

                case OpDeclineRequest:
                {
                    bool removed;
                    lock (_fileLock)
                    {
                        removed = _outgoingRequests.RemoveAll(r => string.Equals(r.UserId, senderUid, StringComparison.OrdinalIgnoreCase)) > 0;
                    }
                    if (removed)
                    {
                        OnFriendsStateChanged?.Invoke();
                    }
                    break;
                }
            }
        }

        private void ClearSessionRequests()
        {
            bool any;
            lock (_fileLock)
            {
                any = _incomingRequests.Count > 0 || _outgoingRequests.Count > 0;
                _incomingRequests.Clear();
                _outgoingRequests.Clear();
            }
            if (any)
            {
                OnFriendsStateChanged?.Invoke();
            }
        }

        private void RefreshFriendsLastKnownNamesFromRoom()
        {
            try
            {
                Player[] players = PhotonNetwork.PlayerList;
                if (players == null) return;
                for (int i = 0; i < players.Length; i++)
                {
                    Player p = players[i];
                    if (p != null && !p.IsLocal && IsFriend(p.UserId))
                    {
                        UpdateFriendNameIfChanged(p.UserId, p.NickName);
                    }
                }
            }
            catch { }
        }

        private static bool ContainsUserId(List<FriendEntry> list, string uid)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].UserId, uid, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static int IndexOfRequest(List<FriendRequestEntry> list, string uid)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].UserId, uid, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        public void OnPlayerEnteredRoom(Player newPlayer)
        {
            if (newPlayer != null && !newPlayer.IsLocal)
            {
                if (IsFriend(newPlayer.UserId))
                {
                    UpdateFriendNameIfChanged(newPlayer.UserId, newPlayer.NickName);
                }
                if (RoomInfoExporter.AreAllOtherPlayersMuted)
                {
                    RoomInfoExporter.SetAllOtherPlayersMuted(true);
                }
                OnFriendsStateChanged?.Invoke();
            }
        }

        public void OnPlayerLeftRoom(Player otherPlayer)
        {
            if (otherPlayer != null && !string.IsNullOrWhiteSpace(otherPlayer.UserId))
            {
                string uid = otherPlayer.UserId.Trim();
                lock (_fileLock)
                {
                    _incomingRequests.RemoveAll(r => string.Equals(r.UserId, uid, StringComparison.OrdinalIgnoreCase));
                    _outgoingRequests.RemoveAll(r => string.Equals(r.UserId, uid, StringComparison.OrdinalIgnoreCase));
                }
                OnFriendsStateChanged?.Invoke();
            }
        }

        public void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
        {
            if (targetPlayer != null)
            {
                if (!targetPlayer.IsLocal && IsFriend(targetPlayer.UserId))
                {
                    UpdateFriendNameIfChanged(targetPlayer.UserId, targetPlayer.NickName);
                }
                OnPlayerCustomPropsUpdated?.Invoke(targetPlayer);
            }
        }

        public void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged) { }
        public void OnMasterClientSwitched(Player newMasterClient) { }
    }
}
