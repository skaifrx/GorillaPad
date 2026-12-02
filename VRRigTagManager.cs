using System;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;

namespace GorillaPad
{
    /// <summary>
    /// Updates in-game VRRig nametags cleanly with throttled intervals and zero per-frame scene searches:
    /// 1. Animates friends' chest nametags (VRRig.playerText1) at ~18 Hz (0.055s) when FriendNameColorEnabled is true.
    /// 2. Syncs GorillaPad users' centered ALL-CAPS pronouns underneath VRRig.playerText1 at 5 Hz (or on property updates).
    /// </summary>
    public class VRRigTagManager : MonoBehaviour
    {
        public static VRRigTagManager Instance { get; private set; }

        private const float FriendSweepIntervalSeconds = 0.055f; // ~18 Hz
        private const float PronounSyncIntervalSeconds = 0.200f; // 5 Hz

        private sealed class PronounTagEntry
        {
            public TextMeshPro Label;
            public Material LastMainMaterial;
            public Material ClonedOutlineMaterial;
            public string LastPronounsText = string.Empty;
            public string LastMainText = string.Empty;
            public float LastMainFontSize = -1f;
        }

        private sealed class AnimatedFriendEntry
        {
            public VRRig Rig;
            public TMP_Text Tmp;
            public string LastText = string.Empty;
            public Color CachedFurColor = Color.white;
        }

        private readonly List<VRRig> _rigListBuffer = new List<VRRig>(24);
        private readonly Dictionary<TMP_Text, AnimatedFriendEntry> _animatedFriendNametags = new Dictionary<TMP_Text, AnimatedFriendEntry>(16);
        private readonly Dictionary<VRRig, PronounTagEntry> _pronounTags = new Dictionary<VRRig, PronounTagEntry>(24);
        private readonly HashSet<VRRig> _activeRigsScratch = new HashSet<VRRig>();
        private readonly List<VRRig> _staleRigsBuffer = new List<VRRig>(8);
        private readonly List<TMP_Text> _staleTmpBuffer = new List<TMP_Text>(8);

        private float _sweepTimer;
        private float _pronounSyncTimer;
        private bool _forceMetadataSync = true;

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            FriendsManager.OnFriendsStateChanged += MarkMetadataDirty;
            FriendsManager.OnPlayerCustomPropsUpdated += OnPlayerPropsUpdated;
        }

        private void OnDisable()
        {
            FriendsManager.OnFriendsStateChanged -= MarkMetadataDirty;
            FriendsManager.OnPlayerCustomPropsUpdated -= OnPlayerPropsUpdated;
        }

        private void OnPlayerPropsUpdated(Player _)
        {
            _forceMetadataSync = true;
        }

        public void MarkMetadataDirty()
        {
            _forceMetadataSync = true;
        }

        public void RestoreAllFriendNametagsImmediate()
        {
            if (_animatedFriendNametags.Count == 0) return;

            foreach (KeyValuePair<TMP_Text, AnimatedFriendEntry> kvp in _animatedFriendNametags)
            {
                RestoreDefaultNametag(kvp.Key);
            }
            _animatedFriendNametags.Clear();
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            _sweepTimer -= dt;
            _pronounSyncTimer -= dt;

            bool runPronounAndMembershipSync = _forceMetadataSync || _pronounSyncTimer <= 0f;
            bool runFriendSweep = ConfigManager.FriendNameColorEnabled && _sweepTimer <= 0f;

            if (!ConfigManager.FriendNameColorEnabled && _animatedFriendNametags.Count > 0)
            {
                RestoreAllFriendNametagsImmediate();
            }

            if (!runPronounAndMembershipSync && !runFriendSweep)
            {
                return;
            }

            if (runPronounAndMembershipSync)
            {
                _forceMetadataSync = false;
                _pronounSyncTimer = PronounSyncIntervalSeconds;
                SyncRigMetadataAndPronouns();
            }

            if (runFriendSweep)
            {
                _sweepTimer = FriendSweepIntervalSeconds;
                UpdateFriendNametagSweep();
            }
        }

        private void SyncRigMetadataAndPronouns()
        {
            RoomInfoExporter.FillActiveSceneVRRigs(_rigListBuffer);
            _activeRigsScratch.Clear();

            bool friendColorEnabled = ConfigManager.FriendNameColorEnabled && PhotonNetwork.InRoom;

            for (int i = 0; i < _rigListBuffer.Count; i++)
            {
                VRRig rig = _rigListBuffer[i];
                if (rig == null || !rig.gameObject.activeInHierarchy)
                    continue;

                _activeRigsScratch.Add(rig);
                Player owner = RoomInfoExporter.FindPhotonPlayerForVRRig(rig);
                TMP_Text mainTmp = rig.playerText1;

                bool canShowNameTag = mainTmp != null &&
                                      mainTmp.gameObject.activeInHierarchy &&
                                      mainTmp.enabled &&
                                      !string.IsNullOrWhiteSpace(mainTmp.text);

                // 1. Track active friends for throttled sweep animation
                bool isFriend = friendColorEnabled &&
                                owner != null &&
                                !owner.IsLocal &&
                                !string.IsNullOrWhiteSpace(owner.UserId) &&
                                FriendsManager.IsFriend(owner.UserId);

                if (isFriend && !string.IsNullOrWhiteSpace(owner.NickName))
                {
                    FriendsManager.UpdateFriendNameIfChanged(owner.UserId, owner.NickName);
                }

                if (isFriend && canShowNameTag)
                {
                    if (!_animatedFriendNametags.TryGetValue(mainTmp, out AnimatedFriendEntry friendEntry))
                    {
                        friendEntry = new AnimatedFriendEntry { Rig = rig, Tmp = mainTmp };
                        _animatedFriendNametags[mainTmp] = friendEntry;
                    }
                    friendEntry.CachedFurColor = RoomInfoExporter.ExtractRigColor(rig);
                }
                else if (mainTmp != null && _animatedFriendNametags.Remove(mainTmp))
                {
                    RestoreDefaultNametag(mainTmp);
                }

                // 2. Centered ALL-CAPS Pronouns directly underneath VRRig.playerText1
                string pronouns = owner != null ? FriendsManager.GetPlayerPronouns(owner) : string.Empty;
                bool showPronouns = canShowNameTag && !string.IsNullOrEmpty(pronouns);
                UpdatePronounTagForRig(rig, mainTmp, pronouns, showPronouns);
            }

            CleanupStaleReferences();
        }

        private void UpdateFriendNametagSweep()
        {
            if (_animatedFriendNametags.Count == 0) return;

            _staleTmpBuffer.Clear();
            float now = Time.unscaledTime;

            foreach (KeyValuePair<TMP_Text, AnimatedFriendEntry> kvp in _animatedFriendNametags)
            {
                AnimatedFriendEntry entry = kvp.Value;
                TMP_Text tmp = entry.Tmp;
                if (tmp == null || entry.Rig == null || !entry.Rig.gameObject.activeInHierarchy ||
                    !tmp.gameObject.activeInHierarchy || !tmp.enabled)
                {
                    _staleTmpBuffer.Add(kvp.Key);
                    continue;
                }

                AnimateFriendNameSweep(entry, now);
            }

            for (int i = 0; i < _staleTmpBuffer.Count; i++)
            {
                _animatedFriendNametags.Remove(_staleTmpBuffer[i]);
            }
        }

        private static void AnimateFriendNameSweep(AnimatedFriendEntry entry, float now)
        {
            TMP_Text tmp = entry.Tmp;
            try
            {
                string currentText = tmp.text ?? string.Empty;
                if (string.IsNullOrEmpty(currentText)) return;

                if (!string.Equals(entry.LastText, currentText, StringComparison.Ordinal) ||
                    tmp.textInfo == null || tmp.textInfo.characterCount == 0)
                {
                    entry.LastText = currentText;
                    tmp.ForceMeshUpdate(ignoreActiveState: false, forceTextReparsing: false);
                }

                TMP_TextInfo textInfo = tmp.textInfo;
                if (textInfo == null || textInfo.characterCount <= 0)
                    return;

                int visibleCount = 0;
                for (int i = 0; i < textInfo.characterCount; i++)
                {
                    if (textInfo.characterInfo[i].isVisible)
                    {
                        visibleCount++;
                    }
                }

                if (visibleCount <= 0)
                    return;

                Color furColor = entry.CachedFurColor;
                furColor.a = 1f;
                float speed = Mathf.Max(4.2f, visibleCount * 1.15f);
                float span = visibleCount + 3.2f;
                float waveHead = Mathf.Repeat(now * speed, span) - 1.6f;
                const float waveRadius = 1.65f;

                int visIdx = 0;
                for (int i = 0; i < textInfo.characterCount; i++)
                {
                    TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
                    if (!charInfo.isVisible)
                        continue;

                    float dist = Mathf.Abs(visIdx - waveHead);
                    float t = Mathf.Clamp01(1f - (dist / waveRadius));
                    t = t * t * (3f - 2f * t);

                    Color32 c = Color.Lerp(Color.white, furColor, t);
                    c.a = 255;

                    int matIndex = charInfo.materialReferenceIndex;
                    int vertIndex = charInfo.vertexIndex;
                    Color32[] vertexColors = textInfo.meshInfo[matIndex].colors32;

                    for (int v = 0; v < 4; v++)
                    {
                        vertexColors[vertIndex + v] = c;
                    }

                    visIdx++;
                }

                tmp.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
            }
            catch { }
        }

        private static void RestoreDefaultNametag(TMP_Text tmp)
        {
            if (tmp == null) return;
            try
            {
                tmp.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: true);
            }
            catch { }
        }

        private void UpdatePronounTagForRig(VRRig rig, TMP_Text mainTmp, string pronouns, bool visible)
        {
            if (!visible)
            {
                if (_pronounTags.TryGetValue(rig, out PronounTagEntry hiddenEntry) &&
                    hiddenEntry.Label != null &&
                    hiddenEntry.Label.gameObject.activeSelf)
                {
                    hiddenEntry.Label.gameObject.SetActive(false);
                }
                return;
            }

            if (!_pronounTags.TryGetValue(rig, out PronounTagEntry entry) || entry.Label == null)
            {
                entry = CreatePronounTagEntry(mainTmp);
                if (entry == null) return;
                _pronounTags[rig] = entry;
            }

            TextMeshPro label = entry.Label;
            if (label.transform.parent != mainTmp.transform)
            {
                label.transform.SetParent(mainTmp.transform, false);
            }

            if (!label.gameObject.activeSelf)
            {
                label.gameObject.SetActive(true);
            }

            if (label.gameObject.layer != mainTmp.gameObject.layer)
            {
                label.gameObject.layer = mainTmp.gameObject.layer;
            }

            if (mainTmp.font != null && label.font != mainTmp.font)
            {
                label.font = mainTmp.font;
            }

            Material mainMat = mainTmp.fontSharedMaterial;
            if (mainMat != null && entry.LastMainMaterial != mainMat)
            {
                ApplyMatchingOutlinedMaterial(entry, mainMat);
            }

            string upperPronouns = pronouns.ToUpperInvariant();
            string mainText = mainTmp.text ?? string.Empty;
            float mainFontSize = mainTmp.fontSize;

            bool needsLayoutUpdate = !string.Equals(entry.LastPronounsText, upperPronouns, StringComparison.Ordinal) ||
                                     !string.Equals(entry.LastMainText, mainText, StringComparison.Ordinal) ||
                                     Mathf.Abs(entry.LastMainFontSize - mainFontSize) > 0.01f;

            if (!needsLayoutUpdate)
                return;

            entry.LastPronounsText = upperPronouns;
            entry.LastMainText = mainText;
            entry.LastMainFontSize = mainFontSize;

            label.text = upperPronouns;

            float targetFontSize = Mathf.Max(0.05f, mainFontSize * 0.48f);
            label.fontSize = targetFontSize;
            label.color = Color.white;

            Bounds textBounds = mainTmp.textBounds;
            if (textBounds.size.y <= 0.0001f)
            {
                mainTmp.ForceMeshUpdate();
                textBounds = mainTmp.textBounds;
            }

            float centerX = textBounds.size.y > 0.0001f ? textBounds.center.x : 0f;
            float bottomY = textBounds.size.y > 0.0001f ? textBounds.min.y : (-mainFontSize * 0.055f);
            float verticalGap = Mathf.Max(0.003f, mainFontSize * 0.006f);

            RectTransform rt = label.rectTransform;
            Vector2 parentPivot = mainTmp.rectTransform != null ? mainTmp.rectTransform.pivot : new Vector2(0.5f, 0.5f);
            rt.anchorMin = parentPivot;
            rt.anchorMax = parentPivot;
            rt.pivot = new Vector2(0.5f, 1.0f);

            float width = Mathf.Max(mainTmp.rectTransform != null ? mainTmp.rectTransform.rect.width : 4f, 4f);
            float height = Mathf.Max(targetFontSize * 0.30f, 0.4f);
            rt.sizeDelta = new Vector2(width, height);
            rt.localPosition = new Vector3(centerX, bottomY - verticalGap, 0f);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
        }

        private static PronounTagEntry CreatePronounTagEntry(TMP_Text mainTmp)
        {
            if (mainTmp == null) return null;

            Transform existing = mainTmp.transform.Find("GorillaPad_PronounTag");
            GameObject go = existing != null ? existing.gameObject : new GameObject("GorillaPad_PronounTag");
            go.layer = mainTmp.gameObject.layer;
            if (existing == null)
            {
                go.transform.SetParent(mainTmp.transform, false);
            }

            TextMeshPro tmp = go.GetComponent<TextMeshPro>() ?? go.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Top;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.richText = false;
            tmp.extraPadding = true;
            tmp.color = Color.white;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            return new PronounTagEntry
            {
                Label = tmp,
                LastMainMaterial = null,
                ClonedOutlineMaterial = null
            };
        }

        private static void ApplyMatchingOutlinedMaterial(PronounTagEntry entry, Material mainMat)
        {
            entry.LastMainMaterial = mainMat;
            if (entry.Label == null || mainMat == null) return;

            try
            {
                if (mainMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                {
                    float existingOutline = mainMat.GetFloat(ShaderUtilities.ID_OutlineWidth);
                    if (existingOutline >= 0.08f)
                    {
                        entry.Label.fontSharedMaterial = mainMat;
                        return;
                    }

                    if (entry.ClonedOutlineMaterial != null)
                    {
                        Destroy(entry.ClonedOutlineMaterial);
                    }

                    Material mat = new Material(mainMat);
                    mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
                    mat.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
                    mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
                    if (mat.HasProperty(ShaderUtilities.ID_FaceDilate))
                    {
                        mat.SetFloat(ShaderUtilities.ID_FaceDilate, Mathf.Max(mat.GetFloat(ShaderUtilities.ID_FaceDilate), 0.04f));
                    }
                    entry.ClonedOutlineMaterial = mat;
                    entry.Label.fontSharedMaterial = mat;
                    return;
                }
            }
            catch { }

            entry.Label.fontSharedMaterial = mainMat;
        }

        private void CleanupStaleReferences()
        {
            _staleRigsBuffer.Clear();
            foreach (KeyValuePair<VRRig, PronounTagEntry> kvp in _pronounTags)
            {
                if (kvp.Key == null || !_activeRigsScratch.Contains(kvp.Key))
                {
                    _staleRigsBuffer.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _staleRigsBuffer.Count; i++)
            {
                VRRig stale = _staleRigsBuffer[i];
                if (_pronounTags.TryGetValue(stale, out PronounTagEntry entry))
                {
                    if (entry.ClonedOutlineMaterial != null)
                    {
                        Destroy(entry.ClonedOutlineMaterial);
                    }
                    if (entry.Label != null)
                    {
                        Destroy(entry.Label.gameObject);
                    }
                    _pronounTags.Remove(stale);
                }
            }

            _staleTmpBuffer.Clear();
            foreach (KeyValuePair<TMP_Text, AnimatedFriendEntry> kvp in _animatedFriendNametags)
            {
                if (kvp.Key == null || kvp.Value.Rig == null || !_activeRigsScratch.Contains(kvp.Value.Rig))
                {
                    _staleTmpBuffer.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _staleTmpBuffer.Count; i++)
            {
                TMP_Text tmp = _staleTmpBuffer[i];
                RestoreDefaultNametag(tmp);
                _animatedFriendNametags.Remove(tmp);
            }
        }

        private void OnDestroy()
        {
            RestoreAllFriendNametagsImmediate();

            foreach (KeyValuePair<VRRig, PronounTagEntry> kvp in _pronounTags)
            {
                if (kvp.Value?.ClonedOutlineMaterial != null)
                {
                    Destroy(kvp.Value.ClonedOutlineMaterial);
                }
                if (kvp.Value?.Label != null)
                {
                    Destroy(kvp.Value.Label.gameObject);
                }
            }
            _pronounTags.Clear();
        }
    }
}
