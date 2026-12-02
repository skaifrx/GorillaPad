using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GorillaPad
{
    /// <summary>
    /// Handles strictly client-side Map Visual Settings (saved in GorillaPad/options.txt):
    /// 1. Leaves: ON / OFF (toggles leaf/foliage MeshRenderers locally without touching colliders)
    /// 2. Time of Day: Default / Morning / Day / Evening / Night (via BetterDayNightManager)
    /// 3. Weather: Clear / Rain / Snow (via BetterDayNightManager + lightweight local particle emitter)
    /// </summary>
    public class MapSettingsManager : MonoBehaviour
    {
        public static MapSettingsManager Instance { get; private set; }

        private readonly List<Renderer> _cachedLeafRenderers = new List<Renderer>(256);
        private bool _leafCacheBuilt;
        private bool _pendingDayNightApply;
        private float _retryDayNightTimer;
        private float _weatherFollowTimer;

        private GameObject _weatherRootObj;
        private ParticleSystem _snowParticleSystem;
        private ParticleSystem _rainFallbackParticleSystem;
        private Material _snowParticleMaterial;
        private Material _rainParticleMaterial;
        private Texture2D _softFlakeTexture;
        private Texture2D _rainStreakTexture;

        private void Awake()
        {
            Instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyAllSettings();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_weatherRootObj != null) Destroy(_weatherRootObj);
            if (_snowParticleMaterial != null) Destroy(_snowParticleMaterial);
            if (_rainParticleMaterial != null) Destroy(_rainParticleMaterial);
            if (_softFlakeTexture != null) Destroy(_softFlakeTexture);
            if (_rainStreakTexture != null) Destroy(_rainStreakTexture);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _leafCacheBuilt = false;
            _cachedLeafRenderers.Clear();
            ApplyAllSettings();
        }

        private void Update()
        {
            if (_pendingDayNightApply)
            {
                _retryDayNightTimer -= Time.unscaledDeltaTime;
                if (_retryDayNightTimer <= 0f)
                {
                    _retryDayNightTimer = 0.50f;
                    if (BetterDayNightManager.instance != null)
                    {
                        _pendingDayNightApply = false;
                        ApplyTimeOfDaySetting();
                        ApplyWeatherSetting();
                    }
                }
            }

            if (_weatherRootObj != null && _weatherRootObj.activeSelf)
            {
                _weatherFollowTimer -= Time.unscaledDeltaTime;
                if (_weatherFollowTimer <= 0f)
                {
                    _weatherFollowTimer = 0.25f;
                    UpdateWeatherEmitterPosition();
                }
            }
        }

        public void ApplyAllSettings()
        {
            ApplyLeavesSetting();
            ApplyTimeOfDaySetting();
            ApplyWeatherSetting();
        }

        public bool AreLeavesAvailable
        {
            get
            {
                if (!_leafCacheBuilt)
                {
                    RebuildLeafRendererCache();
                }
                return _cachedLeafRenderers.Count > 0;
            }
        }

        public void ToggleLeaves()
        {
            _leafCacheBuilt = false;
            RebuildLeafRendererCache();
            if (_cachedLeafRenderers.Count == 0)
            {
                return;
            }

            ConfigManager.MapLeavesEnabled = !ConfigManager.MapLeavesEnabled;
            ConfigManager.Save();
            ApplyLeavesSetting();
        }

        public void CycleTimeOfDay()
        {
            int next = ((int)ConfigManager.MapTimeOfDay + 1) % 5;
            ConfigManager.MapTimeOfDay = (MapTimeOfDayPreset)next;
            ConfigManager.Save();
            ApplyTimeOfDaySetting();
        }

        public void CycleWeather()
        {
            int next = ((int)ConfigManager.MapWeather + 1) % 3;
            ConfigManager.MapWeather = (MapWeatherPreset)next;
            ConfigManager.Save();
            ApplyWeatherSetting();
        }

        public void ApplyLeavesSetting()
        {
            try
            {
                if (!_leafCacheBuilt)
                {
                    RebuildLeafRendererCache();
                }

                bool enabled = ConfigManager.MapLeavesEnabled;
                for (int i = _cachedLeafRenderers.Count - 1; i >= 0; i--)
                {
                    Renderer r = _cachedLeafRenderers[i];
                    if (r == null)
                    {
                        _cachedLeafRenderers.RemoveAt(i);
                        continue;
                    }

                    if (r.enabled != enabled)
                    {
                        r.enabled = enabled;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] ApplyLeavesSetting warning: {ex.Message}");
            }
        }

        private void RebuildLeafRendererCache()
        {
            _cachedLeafRenderers.Clear();
            _leafCacheBuilt = true;

            Renderer[] allRenderers = FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allRenderers == null) return;

            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (r == null || r.gameObject == null) continue;
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;

                int layer = r.gameObject.layer;
                if (layer == 2 || layer == 5) continue;

                if (r.GetComponentInParent<VRRig>() != null || r.GetComponentInParent<GorillaTagger>() != null)
                    continue;

                if (IsLeafOrFoliageRenderer(r))
                {
                    _cachedLeafRenderers.Add(r);
                }
            }
        }

        private static bool IsLeafOrFoliageRenderer(Renderer r)
        {
            string goName = r.gameObject.name ?? string.Empty;
            if (ContainsExcludedKeyword(goName))
                return false;

            if (ContainsLeafKeyword(goName))
                return true;

            Transform parent = r.transform.parent;
            for (int depth = 0; depth < 2 && parent != null; depth++)
            {
                string parentName = parent.name ?? string.Empty;
                if (!ContainsExcludedKeyword(parentName) && ContainsLeafKeyword(parentName))
                {
                    return true;
                }
                parent = parent.parent;
            }

            try
            {
                Material[] mats = r.sharedMaterials;
                if (mats != null)
                {
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material mat = mats[m];
                        if (mat == null) continue;
                        string matName = mat.name;
                        if (!string.IsNullOrEmpty(matName) &&
                            !ContainsExcludedKeyword(matName) &&
                            ContainsLeafKeyword(matName))
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }

            return false;
        }

        private static bool ContainsLeafKeyword(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("leaf", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("leaves", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("foliage", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool ContainsExcludedKeyword(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("trunk", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("bark", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("collider", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("trigger", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("terrain", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("ground", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("floor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("scoreboard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("monitor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("cosmetic", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public void ApplyTimeOfDaySetting()
        {
            try
            {
                BetterDayNightManager bdn = BetterDayNightManager.instance;
                if (bdn == null)
                {
                    _pendingDayNightApply = true;
                    return;
                }

                if (ConfigManager.MapTimeOfDay == MapTimeOfDayPreset.Default)
                {
                    bdn.ClearTimeOfDay(true);
                    return;
                }

                int targetIdx = ResolveTimeOfDayIndex(bdn, ConfigManager.MapTimeOfDay);
                bdn.SetTimeOfDay(targetIdx, true);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] ApplyTimeOfDaySetting warning: {ex.Message}");
            }
        }

        private static int ResolveTimeOfDayIndex(BetterDayNightManager bdn, MapTimeOfDayPreset preset)
        {
            string[] names = bdn.dayNightLightmapNames;
            float[] unlit = bdn.standardUnlitColor;
            int count = names != null && names.Length > 0 ? names.Length : 10;

            int FindByNameTokens(params string[] tokens)
            {
                if (names == null) return -1;
                for (int i = 0; i < names.Length; i++)
                {
                    string n = names[i];
                    if (string.IsNullOrEmpty(n)) continue;
                    string lower = n.ToLowerInvariant();
                    for (int t = 0; t < tokens.Length; t++)
                    {
                        if (lower.Contains(tokens[t])) return i;
                    }
                }
                return -1;
            }

            switch (preset)
            {
                case MapTimeOfDayPreset.Morning:
                {
                    int idx = FindByNameTokens("morning", "dawn", "sunrise", "7am", "6am", "8am");
                    if (idx >= 0) return idx;
                    return Mathf.Clamp(2, 0, count - 1);
                }
                case MapTimeOfDayPreset.Day:
                {
                    int idx = FindByNameTokens("day", "noon", "12pm", "1pm", "10am", "2pm");
                    if (idx >= 0) return idx;
                    if (unlit != null && unlit.Length > 0)
                    {
                        int brightestIdx = 0;
                        float best = float.MinValue;
                        for (int i = 0; i < unlit.Length; i++)
                        {
                            if (unlit[i] > best)
                            {
                                best = unlit[i];
                                brightestIdx = i;
                            }
                        }
                        return Mathf.Clamp(brightestIdx, 0, count - 1);
                    }
                    return Mathf.Clamp(4, 0, count - 1);
                }
                case MapTimeOfDayPreset.Evening:
                {
                    int idx = FindByNameTokens("evening", "sunset", "dusk", "5pm", "6pm", "4pm", "7pm");
                    if (idx >= 0) return idx;
                    return Mathf.Clamp(6, 0, count - 1);
                }
                case MapTimeOfDayPreset.Night:
                {
                    int idx = FindByNameTokens("night", "midnight", "12am", "1am", "10pm", "11pm");
                    if (idx >= 0) return idx;
                    if (unlit != null && unlit.Length > 0)
                    {
                        int darkestIdx = 0;
                        float lowest = float.MaxValue;
                        for (int i = 0; i < unlit.Length; i++)
                        {
                            if (unlit[i] < lowest)
                            {
                                lowest = unlit[i];
                                darkestIdx = i;
                            }
                        }
                        return Mathf.Clamp(darkestIdx, 0, count - 1);
                    }
                    return Mathf.Clamp(9, 0, count - 1);
                }
                default:
                    return 0;
            }
        }

        public void ApplyWeatherSetting()
        {
            try
            {
                BetterDayNightManager bdn = BetterDayNightManager.instance;
                if (bdn == null)
                {
                    _pendingDayNightApply = true;
                }

                MapWeatherPreset preset = ConfigManager.MapWeather;
                if (preset == MapWeatherPreset.Clear)
                {
                    if (bdn != null) bdn.SetFixedWeather(BetterDayNightManager.WeatherType.None, true);
                    SetLocalParticlesActive(snow: false, rain: false);
                }
                else if (preset == MapWeatherPreset.Rain)
                {
                    bool hasNativeRain = bdn != null && bdn.weatherSystems != null && bdn.weatherSystems.Length > 0;
                    if (bdn != null) bdn.SetFixedWeather(BetterDayNightManager.WeatherType.Raining, true);
                    SetLocalParticlesActive(snow: false, rain: !hasNativeRain);
                }
                else if (preset == MapWeatherPreset.Snow)
                {
                    if (bdn != null) bdn.SetFixedWeather(BetterDayNightManager.WeatherType.None, true);
                    SetLocalParticlesActive(snow: true, rain: false);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] ApplyWeatherSetting warning: {ex.Message}");
            }
        }

        private void SetLocalParticlesActive(bool snow, bool rain)
        {
            bool anyActive = snow || rain;
            if (!anyActive)
            {
                if (_snowParticleSystem != null) _snowParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (_rainFallbackParticleSystem != null) _rainFallbackParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (_weatherRootObj != null) _weatherRootObj.SetActive(false);
                return;
            }

            EnsureLocalWeatherSystemsExist();
            if (_weatherRootObj != null) _weatherRootObj.SetActive(true);
            UpdateWeatherEmitterPosition();

            if (_snowParticleSystem != null)
            {
                if (snow)
                {
                    if (!_snowParticleSystem.isPlaying) _snowParticleSystem.Play();
                }
                else
                {
                    _snowParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (_rainFallbackParticleSystem != null)
            {
                if (rain)
                {
                    if (!_rainFallbackParticleSystem.isPlaying) _rainFallbackParticleSystem.Play();
                }
                else
                {
                    _rainFallbackParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void UpdateWeatherEmitterPosition()
        {
            if (_weatherRootObj == null) return;

            Vector3 anchor = Vector3.zero;
            if (Camera.main != null)
            {
                anchor = Camera.main.transform.position;
            }
            else if (GorillaLocomotion.GTPlayer.Instance != null)
            {
                anchor = GorillaLocomotion.GTPlayer.Instance.transform.position + Vector3.up * 1.4f;
            }

            _weatherRootObj.transform.position = anchor + new Vector3(0f, 5.2f, 0f);
        }

        private void EnsureLocalWeatherSystemsExist()
        {
            if (_weatherRootObj != null) return;

            _weatherRootObj = new GameObject("GorillaPad_LocalWeather");
            DontDestroyOnLoad(_weatherRootObj);

            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader == null) spriteShader = Shader.Find("UI/Default");

            _softFlakeTexture = CreateSoftCircleTexture(16);
            _snowParticleMaterial = new Material(spriteShader)
            {
                mainTexture = _softFlakeTexture,
                color = new Color(0.96f, 0.98f, 1.00f, 0.85f)
            };

            _rainStreakTexture = CreateRainStreakTexture(8, 24);
            _rainParticleMaterial = new Material(spriteShader)
            {
                mainTexture = _rainStreakTexture,
                color = new Color(0.75f, 0.86f, 0.98f, 0.55f)
            };

            // Snow ParticleSystem (lightweight local snowfall)
            GameObject snowObj = new GameObject("LocalSnowEmitter");
            snowObj.transform.SetParent(_weatherRootObj.transform, false);
            _snowParticleSystem = snowObj.AddComponent<ParticleSystem>();
            ConfigureParticleSystem(_snowParticleSystem, isSnow: true, _snowParticleMaterial);

            // Rain fallback ParticleSystem (only used on maps without BetterDayNightManager rain)
            GameObject rainObj = new GameObject("LocalRainEmitter");
            rainObj.transform.SetParent(_weatherRootObj.transform, false);
            _rainFallbackParticleSystem = rainObj.AddComponent<ParticleSystem>();
            ConfigureParticleSystem(_rainFallbackParticleSystem, isSnow: false, _rainParticleMaterial);
        }

        private static void ConfigureParticleSystem(ParticleSystem ps, bool isSnow, Material mat)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = isSnow ? 160 : 200;
            main.startLifetime = isSnow ? 4.2f : 1.15f;
            main.startSpeed = isSnow ? 0.55f : 14.0f;
            main.startSize = isSnow ? 0.055f : 0.14f;
            main.startColor = isSnow
                ? new Color(0.95f, 0.97f, 1.00f, 0.82f)
                : new Color(0.76f, 0.86f, 0.98f, 0.55f);
            main.gravityModifier = isSnow ? 0.04f : 0.65f;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = isSnow ? 36f : 120f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(13f, 0.4f, 13f);
            shape.rotation = new Vector3(90f, 0f, 0f);

            if (isSnow)
            {
                ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                vel.y = new ParticleSystem.MinMaxCurve(-1.45f, -0.95f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            }

            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Texture2D CreateSoftCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRainStreakTexture(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float ny = 1f - Mathf.Abs((y - cy) / cy);
                for (int x = 0; x < w; x++)
                {
                    float nx = 1f - Mathf.Abs((x - cx) / cx);
                    float a = Mathf.Clamp01(nx * ny);
                    pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
