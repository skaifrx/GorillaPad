using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GorillaPad
{
    /// <summary>
    /// Smart Bi-Directional Marquee Scroll component with soft Left/Right alpha gradient edge fades.
    /// - Automatically inspects the Unicode characters of the assigned text:
    ///   If Arabic / RTL script (\u0600–\u06FF, \u0750–\u077F, \u08A0–\u08FF, \uFB50–\uFDFF, \uFE70–\uFEFF)
    ///   is detected, smoothly scrolls Right-to-Left (RTL) with pauses at the ends;
    ///   otherwise scrolls Left-to-Right (LTR).
    /// - When the text fits inside the viewport, keeps it centered and hides the edge fade overlays.
    /// </summary>
    public class MarqueeText : MonoBehaviour
    {
        public RectTransform ViewportRect;
        public RectTransform TextRect;
        public TextMeshProUGUI TextComponent;
        public Image LeftEdgeFadeImage;
        public Image RightEdgeFadeImage;

        public float ScrollSpeedPixelsPerSecond = 34f;
        public float EndpointPauseSeconds = 1.35f;

        private string _currentText = string.Empty;
        private bool _isRtlScript;
        private bool _isOverflowing;
        private float _overflowWidth;
        private float _scrollPhaseTimer;
        private float _cycleDuration;

        public void SetText(string newText)
        {
            string safe = newText ?? string.Empty;
            if (string.Equals(_currentText, safe, StringComparison.Ordinal) && TextComponent != null)
            {
                RecalculateBounds(resetTimer: false);
                return;
            }

            _currentText = safe;
            _isRtlScript = ContainsArabicOrRtlScript(safe);

            if (TextComponent != null)
            {
                // Ensure dynamic font asset has all characters from the track title/artist/album warmed up
                if (TextComponent.font != null && TextComponent.font.atlasPopulationMode == AtlasPopulationMode.Dynamic)
                {
                    try
                    {
                        TextComponent.font.TryAddCharacters(safe);
                    }
                    catch { }
                }

                TextComponent.text = safe;
                TextComponent.ForceMeshUpdate(ignoreActiveState: true);
            }

            RecalculateBounds(resetTimer: true);
        }

        public void RecalculateBounds(bool resetTimer)
        {
            if (ViewportRect == null || TextRect == null || TextComponent == null)
                return;

            float viewportW = Mathf.Max(40f, ViewportRect.rect.width);
            float preferredW = TextComponent.GetPreferredValues(_currentText, 10000f, 100f).x;

            _isOverflowing = preferredW > (viewportW - 6f);
            if (_isOverflowing)
            {
                float paddedTextW = preferredW + 16f;
                TextRect.sizeDelta = new Vector2(paddedTextW, ViewportRect.rect.height);
                _overflowWidth = Mathf.Max(4f, paddedTextW - viewportW);

                float travelTime = _overflowWidth / Mathf.Max(8f, ScrollSpeedPixelsPerSecond);
                _cycleDuration = (EndpointPauseSeconds * 2f) + (travelTime * 2f);
            }
            else
            {
                TextRect.sizeDelta = new Vector2(viewportW, ViewportRect.rect.height);
                TextRect.anchoredPosition = Vector2.zero;
                _overflowWidth = 0f;
            }

            if (resetTimer)
            {
                _scrollPhaseTimer = 0f;
            }

            if (LeftEdgeFadeImage != null)
                LeftEdgeFadeImage.gameObject.SetActive(_isOverflowing);

            if (RightEdgeFadeImage != null)
                RightEdgeFadeImage.gameObject.SetActive(_isOverflowing);
        }

        private void Update()
        {
            if (!_isOverflowing || TextRect == null || _overflowWidth <= 0.5f)
                return;

            _scrollPhaseTimer += Time.unscaledDeltaTime;
            if (_cycleDuration > 0.01f && _scrollPhaseTimer >= _cycleDuration)
            {
                _scrollPhaseTimer %= _cycleDuration;
            }

            float travelTime = _overflowWidth / Mathf.Max(8f, ScrollSpeedPixelsPerSecond);
            float t = _scrollPhaseTimer;
            float normalizedPos; // 0.0 = start edge, 1.0 = end edge

            if (t < EndpointPauseSeconds)
            {
                normalizedPos = 0f;
            }
            else if (t < EndpointPauseSeconds + travelTime)
            {
                float raw = (t - EndpointPauseSeconds) / Mathf.Max(0.01f, travelTime);
                normalizedPos = Mathf.SmoothStep(0f, 1f, raw);
            }
            else if (t < (EndpointPauseSeconds * 2f) + travelTime)
            {
                normalizedPos = 1f;
            }
            else
            {
                float raw = (t - ((EndpointPauseSeconds * 2f) + travelTime)) / Mathf.Max(0.01f, travelTime);
                normalizedPos = 1f - Mathf.SmoothStep(0f, 1f, raw);
            }

            float halfOverflow = _overflowWidth * 0.5f;

            // LTR: starts showing left side (+halfOverflow) and scrolls toward right side (-halfOverflow)
            // Arabic / RTL: starts showing right side (-halfOverflow) and scrolls right-to-left (+halfOverflow)
            float startX = _isRtlScript ? -halfOverflow : halfOverflow;
            float endX = _isRtlScript ? halfOverflow : -halfOverflow;

            float currentX = Mathf.Lerp(startX, endX, normalizedPos);
            TextRect.anchoredPosition = new Vector2(currentX, 0f);
        }

        /// <summary>
        /// Inspects Unicode code points for Arabic / RTL script blocks:
        /// \u0600–\u06FF, \u0750–\u077F, \u08A0–\u08FF, \uFB50–\uFDFF, \uFE70–\uFEFF.
        /// </summary>
        public static bool ContainsArabicOrRtlScript(string text)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if ((c >= '\u0600' && c <= '\u06FF') ||
                    (c >= '\u0750' && c <= '\u077F') ||
                    (c >= '\u08A0' && c <= '\u08FF') ||
                    (c >= '\uFB50' && c <= '\uFDFF') ||
                    (c >= '\uFE70' && c <= '\uFEFF'))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
