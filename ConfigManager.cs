using System;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using UnityEngine;

namespace GorillaPad
{
    public enum MenuTriggerMode
    {
        TripleTap = 0,
        DoubleTap = 1,
        Hold1s = 2
    }

    public enum MapTimeOfDayPreset
    {
        Default = 0,
        Morning = 1,
        Day = 2,
        Evening = 3,
        Night = 4
    }

    public enum MapWeatherPreset
    {
        Clear = 0,
        Rain = 1,
        Snow = 2
    }

    /// <summary>
    /// Manages persistent user configuration in &lt;ModDLLFolder&gt;/GorillaPad/options.txt.
    /// </summary>
    public static class ConfigManager
    {
        public const float MinScaleMultiplier = 0.80f;
        public const float MaxScaleMultiplier = 1.40f;
        public const float ScaleStep = 0.10f;
        public const float DefaultHandFollowSpeed = 22.0f;

        public static readonly string[] PronounOptions = new[]
        {
            "NONE",
            "HE/HIM",
            "SHE/HER",
            "THEY/THEM",
            "HE/THEY",
            "SHE/THEY",
            "THEY/HE",
            "THEY/SHE",
            "HE/SHE",
            "SHE/HE",
            "HE/IT",
            "SHE/IT",
            "THEY/IT",
            "IT/ITS",
            "ANY/ALL",
            "ASK ME",
            "NO PRONOUNS",
            "XE/XEM",
            "ZE/ZIR",
            "ZE/HIR",
            "EY/EM",
            "FAE/FAER",
            "VE/VER",
            "NE/NEM",
            "PER/PERS"
        };

        public static bool MediaControlEnabled { get; set; } = false;
        public static int ThemeIndex { get; set; } = 0; // 0 = Dark, 1 = Light, 2 = Midnight OLED, 3 = Nordic Slate, 4 = Forest Moss, 5 = Classic
        public static float MenuScale { get; set; } = 1.00f;
        public static float HandFollowSpeed { get; set; } = DefaultHandFollowSpeed;
        public static bool SoundEffectsEnabled { get; set; } = true;
        public static bool RgbMenuName { get; set; } = false;
        public static bool Clock24Hour { get; set; } = true;
        public static bool FriendNameColorEnabled { get; set; } = true;
        public static MenuTriggerMode MenuTrigger { get; set; } = MenuTriggerMode.TripleTap;
        public static string SelectedPronouns { get; set; } = "NONE";

        // Client-Side Map Settings (saved in GorillaPad/options.txt)
        public static bool MapLeavesEnabled { get; set; } = true;
        public static MapTimeOfDayPreset MapTimeOfDay { get; set; } = MapTimeOfDayPreset.Default;
        public static MapWeatherPreset MapWeather { get; set; } = MapWeatherPreset.Clear;

        // Advanced Settings (wrist pose smoothing + fine-tune offsets)
        public const float PosOffsetStep = 0.01f;
        public const float PosOffsetLimit = 0.30f;
        public const int RotOffsetStep = 5;
        public const int RotOffsetLimit = 180;

        public static bool SmoothPosition { get; set; } = true;
        public static bool SmoothRotation { get; set; } = true;
        public static float MenuPosX { get; set; } = 0f;
        public static float MenuPosY { get; set; } = 0f;
        public static float MenuPosZ { get; set; } = 0f;
        public static int MenuRotX { get; set; } = 0;
        public static int MenuRotY { get; set; } = 0;
        public static int MenuRotZ { get; set; } = 0;

        public static void ResetPoseOffsets()
        {
            MenuPosX = 0f;
            MenuPosY = 0f;
            MenuPosZ = 0f;
            MenuRotX = 0;
            MenuRotY = 0;
            MenuRotZ = 0;
        }

        public static string GetMenuTriggerLabel()
        {
            return GetMenuTriggerLabel(MenuTrigger);
        }

        public static string GetMenuTriggerLabel(MenuTriggerMode mode)
        {
            switch (mode)
            {
                case MenuTriggerMode.DoubleTap:
                    return "2x Tap";
                case MenuTriggerMode.Hold1s:
                    return "Hold 1s";
                default:
                    return "3x Tap";
            }
        }

        public static string GetMapTimeOfDayLabel()
        {
            switch (MapTimeOfDay)
            {
                case MapTimeOfDayPreset.Morning: return "Morning";
                case MapTimeOfDayPreset.Day: return "Day";
                case MapTimeOfDayPreset.Evening: return "Evening";
                case MapTimeOfDayPreset.Night: return "Night";
                default: return "Default";
            }
        }

        public static string GetMapWeatherLabel()
        {
            switch (MapWeather)
            {
                case MapWeatherPreset.Rain: return "Rain";
                case MapWeatherPreset.Snow: return "Snow";
                default: return "Clear";
            }
        }

        public static string GetNormalizedPronounsOrEmpty()
        {
            string norm = NormalizePronounSelection(SelectedPronouns);
            return string.Equals(norm, "NONE", StringComparison.OrdinalIgnoreCase) ? string.Empty : norm;
        }

        public static string NormalizePronounSelection(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "NONE";

            string upper = raw.Trim().ToUpperInvariant();
            for (int i = 0; i < PronounOptions.Length; i++)
            {
                if (string.Equals(PronounOptions[i], upper, StringComparison.Ordinal))
                {
                    return PronounOptions[i];
                }
            }

            return "NONE";
        }

        public static string GetStorageFolder()
        {
            string basePluginDir = Plugin.Instance != null
                ? Plugin.Instance.GetPluginDirectory()
                : Paths.PluginPath;

            if (string.IsNullOrWhiteSpace(basePluginDir))
            {
                basePluginDir = AppDomain.CurrentDomain.BaseDirectory;
            }

            string folder = Path.Combine(basePluginDir, "GorillaPad");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            return folder;
        }

        public static string GetOptionsFilePath()
        {
            return Path.Combine(GetStorageFolder(), "options.txt");
        }

        public static void Load()
        {
            try
            {
                string path = GetOptionsFilePath();
                if (!File.Exists(path))
                {
                    Save();
                    return;
                }

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i]?.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#") || line.StartsWith("//"))
                        continue;

                    int eqIdx = line.IndexOf('=');
                    if (eqIdx <= 0) continue;

                    string key = line.Substring(0, eqIdx).Trim();
                    string val = line.Substring(eqIdx + 1).Trim();

                    if (key.Equals("MediaControl", StringComparison.OrdinalIgnoreCase))
                    {
                        MediaControlEnabled = ParseBoolFlexible(val, defaultValue: false);
                    }
                    else if (key.Equals("Theme", StringComparison.OrdinalIgnoreCase))
                    {
                        ThemeIndex = ResolveThemeIndexByName(val);
                    }
                    else if (key.Equals("MenuScale", StringComparison.OrdinalIgnoreCase))
                    {
                        if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedScale))
                        {
                            MenuScale = Mathf.Clamp(Mathf.Round(parsedScale * 10f) / 10f, MinScaleMultiplier, MaxScaleMultiplier);
                        }
                    }
                    else if (key.Equals("HandFollowSpeed", StringComparison.OrdinalIgnoreCase))
                    {
                        if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedSpeed))
                        {
                            HandFollowSpeed = Mathf.Clamp(parsedSpeed, 5f, 60f);
                        }
                    }
                    else if (key.Equals("SoundEffects", StringComparison.OrdinalIgnoreCase))
                    {
                        SoundEffectsEnabled = ParseBoolFlexible(val, defaultValue: true);
                    }
                    else if (key.Equals("RgbMenuName", StringComparison.OrdinalIgnoreCase))
                    {
                        RgbMenuName = ParseBoolFlexible(val, defaultValue: false);
                    }
                    else if (key.Equals("Clock24Hour", StringComparison.OrdinalIgnoreCase))
                    {
                        Clock24Hour = ParseBoolFlexible(val, defaultValue: true);
                    }
                    else if (key.Equals("FriendNameColor", StringComparison.OrdinalIgnoreCase))
                    {
                        FriendNameColorEnabled = ParseBoolFlexible(val, defaultValue: true);
                    }
                    else if (key.Equals("MenuTrigger", StringComparison.OrdinalIgnoreCase))
                    {
                        MenuTrigger = ParseMenuTriggerMode(val);
                    }
                    else if (key.Equals("Pronouns", StringComparison.OrdinalIgnoreCase))
                    {
                        SelectedPronouns = NormalizePronounSelection(val);
                    }
                    else if (key.Equals("MapLeaves", StringComparison.OrdinalIgnoreCase))
                    {
                        MapLeavesEnabled = ParseBoolFlexible(val, defaultValue: true);
                    }
                    else if (key.Equals("MapTimeOfDay", StringComparison.OrdinalIgnoreCase))
                    {
                        MapTimeOfDay = ParseMapTimeOfDayPreset(val);
                    }
                    else if (key.Equals("MapWeather", StringComparison.OrdinalIgnoreCase))
                    {
                        MapWeather = ParseMapWeatherPreset(val);
                    }
                    else if (key.Equals("SmoothPosition", StringComparison.OrdinalIgnoreCase))
                    {
                        SmoothPosition = ParseBoolFlexible(val, defaultValue: true);
                    }
                    else if (key.Equals("SmoothRotation", StringComparison.OrdinalIgnoreCase))
                    {
                        SmoothRotation = ParseBoolFlexible(val, defaultValue: true);
                    }
                    else if (key.Equals("MenuPosX", StringComparison.OrdinalIgnoreCase))
                    {
                        MenuPosX = ParseFloatClamped(val, 0f, PosOffsetLimit);
                    }
                    else if (key.Equals("MenuPosY", StringComparison.OrdinalIgnoreCase))
                    {
                        MenuPosY = ParseFloatClamped(val, 0f, PosOffsetLimit);
                    }
                    else if (key.Equals("MenuPosZ", StringComparison.OrdinalIgnoreCase))
                    {
                        MenuPosZ = ParseFloatClamped(val, 0f, PosOffsetLimit);
                    }
                    else if (key.Equals("MenuRotX", StringComparison.OrdinalIgnoreCase))
                    {
                        MenuRotX = Mathf.RoundToInt(ParseFloatClamped(val, 0f, RotOffsetLimit));
                    }
                    else if (key.Equals("MenuRotY", StringComparison.OrdinalIgnoreCase))
                    {
                        MenuRotY = Mathf.RoundToInt(ParseFloatClamped(val, 0f, RotOffsetLimit));
                    }
                    else if (key.Equals("MenuRotZ", StringComparison.OrdinalIgnoreCase))
                    {
                        MenuRotZ = Mathf.RoundToInt(ParseFloatClamped(val, 0f, RotOffsetLimit));
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] Failed to load options.txt (using defaults): {ex.Message}");
            }
        }

        public static void Save()
        {
            try
            {
                string path = GetOptionsFilePath();
                int clampedTheme = Mathf.Clamp(ThemeIndex, 0, MenuManager.ThemePresets.Length - 1);
                string themeKey = MenuManager.ThemePresets[clampedTheme].ConfigKey;

                StringBuilder sb = new StringBuilder(384);
                sb.AppendLine($"MediaControl={(MediaControlEnabled ? "true" : "false")}");
                sb.AppendLine($"Theme={themeKey}");
                sb.AppendLine($"MenuScale={MenuScale.ToString("0.0", CultureInfo.InvariantCulture)}");
                sb.AppendLine($"HandFollowSpeed={HandFollowSpeed.ToString("0.0", CultureInfo.InvariantCulture)}");
                sb.AppendLine($"SoundEffects={(SoundEffectsEnabled ? "true" : "false")}");
                sb.AppendLine($"RgbMenuName={(RgbMenuName ? "true" : "false")}");
                sb.AppendLine($"Clock24Hour={(Clock24Hour ? "true" : "false")}");
                sb.AppendLine($"FriendNameColor={(FriendNameColorEnabled ? "true" : "false")}");
                sb.AppendLine($"MenuTrigger={GetMenuTriggerConfigValue(MenuTrigger)}");
                sb.AppendLine($"Pronouns={NormalizePronounSelection(SelectedPronouns)}");
                sb.AppendLine($"MapLeaves={(MapLeavesEnabled ? "true" : "false")}");
                sb.AppendLine($"MapTimeOfDay={GetMapTimeOfDayLabel()}");
                sb.AppendLine($"MapWeather={GetMapWeatherLabel()}");
                sb.AppendLine($"SmoothPosition={(SmoothPosition ? "true" : "false")}");
                sb.AppendLine($"SmoothRotation={(SmoothRotation ? "true" : "false")}");
                sb.AppendLine($"MenuPosX={MenuPosX.ToString("0.00", CultureInfo.InvariantCulture)}");
                sb.AppendLine($"MenuPosY={MenuPosY.ToString("0.00", CultureInfo.InvariantCulture)}");
                sb.AppendLine($"MenuPosZ={MenuPosZ.ToString("0.00", CultureInfo.InvariantCulture)}");
                sb.AppendLine($"MenuRotX={MenuRotX.ToString(CultureInfo.InvariantCulture)}");
                sb.AppendLine($"MenuRotY={MenuRotY.ToString(CultureInfo.InvariantCulture)}");
                sb.AppendLine($"MenuRotZ={MenuRotZ.ToString(CultureInfo.InvariantCulture)}");

                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] Failed to save options.txt: {ex.Message}");
            }
        }

        private static string GetMenuTriggerConfigValue(MenuTriggerMode mode)
        {
            switch (mode)
            {
                case MenuTriggerMode.DoubleTap:
                    return "2xTap";
                case MenuTriggerMode.Hold1s:
                    return "Hold1s";
                default:
                    return "3xTap";
            }
        }

        private static MenuTriggerMode ParseMenuTriggerMode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return MenuTriggerMode.TripleTap;

            string cleaned = raw.Trim().Replace(" ", "").ToUpperInvariant();
            if (cleaned.Contains("2X") || cleaned.Contains("DOUBLE") || cleaned == "1")
                return MenuTriggerMode.DoubleTap;
            if (cleaned.Contains("HOLD") || cleaned.Contains("1S") || cleaned == "2")
                return MenuTriggerMode.Hold1s;

            return MenuTriggerMode.TripleTap;
        }

        private static MapTimeOfDayPreset ParseMapTimeOfDayPreset(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return MapTimeOfDayPreset.Default;
            string cleaned = raw.Trim().ToUpperInvariant();
            if (cleaned.Contains("MORN") || cleaned == "1") return MapTimeOfDayPreset.Morning;
            if (cleaned.Contains("DAY") || cleaned.Contains("NOON") || cleaned == "2") return MapTimeOfDayPreset.Day;
            if (cleaned.Contains("EVEN") || cleaned.Contains("SUNSET") || cleaned == "3") return MapTimeOfDayPreset.Evening;
            if (cleaned.Contains("NIGHT") || cleaned == "4") return MapTimeOfDayPreset.Night;
            return MapTimeOfDayPreset.Default;
        }

        private static MapWeatherPreset ParseMapWeatherPreset(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return MapWeatherPreset.Clear;
            string cleaned = raw.Trim().ToUpperInvariant();
            if (cleaned.Contains("RAIN") || cleaned == "1") return MapWeatherPreset.Rain;
            if (cleaned.Contains("SNOW") || cleaned == "2") return MapWeatherPreset.Snow;
            return MapWeatherPreset.Clear;
        }

        private static float ParseFloatClamped(string raw, float fallback, float absLimit)
        {
            if (float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) &&
                !float.IsNaN(v) && !float.IsInfinity(v))
            {
                return Mathf.Clamp(v, -absLimit, absLimit);
            }
            return fallback;
        }

        private static bool ParseBoolFlexible(string raw, bool defaultValue)
        {
            if (string.IsNullOrWhiteSpace(raw)) return defaultValue;
            string t = raw.Trim();
            if (t.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("on", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("1", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("yes", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (t.Equals("false", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("off", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("0", StringComparison.OrdinalIgnoreCase) ||
                t.Equals("no", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return defaultValue;
        }

        public static int ResolveThemeIndexByName(string nameOrKey)
        {
            if (string.IsNullOrWhiteSpace(nameOrKey)) return 0;
            string cleaned = nameOrKey.Trim().Replace(" ", "");

            for (int i = 0; i < MenuManager.ThemePresets.Length; i++)
            {
                if (string.Equals(MenuManager.ThemePresets[i].ConfigKey, cleaned, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(MenuManager.ThemePresets[i].Name.Replace(" ", ""), cleaned, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            if (cleaned.IndexOf("Light", StringComparison.OrdinalIgnoreCase) >= 0) return 1;
            if (cleaned.IndexOf("Midnight", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleaned.IndexOf("OLED", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 2;
            }
            if (cleaned.IndexOf("Nordic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleaned.IndexOf("Ice", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 3;
            }
            if (cleaned.IndexOf("Forest", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleaned.IndexOf("Moss", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleaned.IndexOf("Emerald", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 4;
            }
            if (cleaned.IndexOf("Classic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleaned.IndexOf("Violet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleaned.IndexOf("Void", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleaned.IndexOf("Crimson", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleaned.IndexOf("Character", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 5;
            }

            return 0;
        }
    }
}
