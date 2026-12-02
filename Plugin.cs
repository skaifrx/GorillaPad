using System;
using System.IO;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace GorillaPad
{
    public static class PluginInfo
    {
        public const string GUID = "com.skaifrx.gorillapad";
        public const string Name = "GorillaPad";
        public const string Author = "skaifrx";
        public const string Version = "1.0.0";
        public const string DisplayVersion = "v1.0.0";
    }

    [BepInPlugin(PluginInfo.GUID, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        public static Plugin Instance { get; private set; }
        private Harmony _harmony;
        private GameObject _modRootObject;
        private bool _initialized;

        private void Awake()
        {
            Instance = this;

            try
            {
                _harmony = new Harmony(PluginInfo.GUID);
                _harmony.PatchAll(typeof(Plugin).Assembly);
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"[GorillaPad] Harmony patch warning (non-fatal): {ex.Message}");
            }

            Logger.LogInfo($"{PluginInfo.Name} ({PluginInfo.DisplayVersion}) by {PluginInfo.Author} loaded.");
        }

        private void Update()
        {
            if (!_initialized && GorillaTagger.Instance != null)
            {
                InitializeMenuSystem();
            }
        }

        public void InitializeMenuSystem()
        {
            if (_initialized) return;
            _initialized = true;

            try
            {
                ConfigManager.Load();
                FriendsManager.Load();

                _modRootObject = new GameObject("GorillaPad_Root");
                DontDestroyOnLoad(_modRootObject);

                _modRootObject.AddComponent<MapSettingsManager>();
                _modRootObject.AddComponent<PlayerCheckerSelector>();
                _modRootObject.AddComponent<MediaController>();
                _modRootObject.AddComponent<FriendsManager>();
                _modRootObject.AddComponent<VRRigTagManager>();
                _modRootObject.AddComponent<MenuManager>();

                Logger.LogInfo($"[GorillaPad] Menu system ({PluginInfo.DisplayVersion}) initialized successfully.");
            }
            catch (Exception ex)
            {
                Logger.LogError($"[GorillaPad] Failed to initialize menu system: {ex}");
            }
        }

        /// <summary>
        /// Returns the directory path where the GorillaPad mod .dll is located using BepInEx Info.Location.
        /// </summary>
        public string GetPluginDirectory()
        {
            try
            {
                if (Info != null && !string.IsNullOrEmpty(Info.Location))
                {
                    string dir = Path.GetDirectoryName(Info.Location);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        return dir;
                    }
                }
            }
            catch { }

            try
            {
                string asmLoc = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(asmLoc))
                {
                    string dir = Path.GetDirectoryName(asmLoc);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        return dir;
                    }
                }
            }
            catch { }

            return Paths.PluginPath;
        }

        private void OnDestroy()
        {
            if (_modRootObject != null)
            {
                Destroy(_modRootObject);
            }
            _harmony?.UnpatchSelf();
        }
    }

    /// <summary>
    /// Ensures the menu initializes immediately when GorillaTagger finishes waking up.
    /// </summary>
    [HarmonyPatch(typeof(GorillaTagger), "Awake")]
    internal static class GorillaTaggerAwakePatch
    {
        private static void Postfix()
        {
            if (Plugin.Instance != null)
            {
                Plugin.Instance.InitializeMenuSystem();
            }
        }
    }
}
