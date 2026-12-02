using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GorillaPad
{
    public enum MenuButtonStyle
    {
        PrimaryCard,
        PillButton,
        BackCircle,
        DangerLeave,
        FramelessIcon
    }

    /// <summary>
    /// Dual-mode interactive button supporting:
    /// 1. VR Physical Index Fingertip Trigger Colliders:
    ///    - Strictly trigger-only (collider.isTrigger = true) on Layer 2 (Ignore Raycast) with Physics.IgnoreCollision
    ///      against GTPlayer body/head/hand followers so the menu NEVER acts as a solid air-platform.
    ///    - Walking/Running velocity gate (ignores touches when pressing hand speed &gt; 1.6f m/s).
    ///    - Brief 0.05s intentional contact hold check before firing a press.
    /// 2. PC Mouse Pointer Hover &amp; Click (IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler)
    ///    with smooth border/surface tint transitions, 0.97f card press pulse, and 1.12x hover / 0.88x click spring on media icons.
    /// </summary>
    public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public const float GlobalCooldownSeconds = 0.28f;
        public const float MaxPressingHandSpeedMetersPerSec = 1.60f;
        public const float RequiredVRContactHoldSeconds = 0.05f;

        public const float CardPressPulseScale = 0.992f;
        public const float CardHoverElevationScale = 1.00f;

        // Media Playback Icon Button Scales (subtle restrained micro-feedback)
        public const float IconHoverScale = 1.03f;
        public const float IconPressPulseScale = 0.95f;

        private static float _lastGlobalPressTime = -10f;
        private static bool _requireFingerExitBeforeNextPress;
        private static Collider _activePressingFingerCollider;

        public Action OnPressed;
        public Image BackgroundImage;
        public Image BorderImage;
        public Image IconImage;
        public MenuButtonStyle Style = MenuButtonStyle.PrimaryCard;

        // Flat minimalist palette (#15171C card surface, #23262E 1px border)
        public Color NormalBgColor = new Color(0.082f, 0.090f, 0.110f, 0.98f);     // #15171C
        public Color HoverBgColor = new Color(0.114f, 0.125f, 0.153f, 0.99f);      // #1D2027
        public Color PressedBgColor = new Color(0.145f, 0.161f, 0.196f, 1.00f);    // #252932

        public Color NormalBorderColor = new Color(0.137f, 0.149f, 0.180f, 0.95f); // #23262E
        public Color HoverBorderColor = new Color(0.280f, 0.310f, 0.375f, 0.98f);  // Clean elevated border

        public Color NormalIconColor = new Color(0.72f, 0.76f, 0.82f, 0.92f);
        public Color HoverIconColor = Color.white;

        private BoxCollider _vrTriggerCollider;
        private RectTransform _rectTransform;
        private bool _isHovered;
        private bool _isVRProximityHovered;
        private bool _isPressedVisual;
        private float _pressedVisualTimer;

        // 0.05s intentional contact hold tracking for VR fingertip touches
        private Collider _pendingContactCollider;
        private float _pendingContactTimer;

        private Color _currentBgColor;
        private Color _currentBorderColor;
        private Color _currentIconColor;
        private float _currentScaleFactor = 1f;

        public static void NotifyPageOrStateTransition()
        {
            _lastGlobalPressTime = Time.unscaledTime;
            if (_activePressingFingerCollider != null)
            {
                _requireFingerExitBeforeNextPress = true;
            }
        }

        public static bool IsOnGlobalCooldown()
        {
            return (Time.unscaledTime - _lastGlobalPressTime) < GlobalCooldownSeconds;
        }

        private void Awake()
        {
            // Assign Layer 2 (Ignore Raycast) so Gorilla Tag locomotion raycasts/spherecasts never hit menu buttons
            gameObject.layer = 2;
            _rectTransform = GetComponent<RectTransform>();
            _currentBgColor = NormalBgColor;
            _currentBorderColor = NormalBorderColor;
            _currentIconColor = NormalIconColor;
            _currentScaleFactor = 1f;
            EnsureVRCollider();
        }

        private void OnEnable()
        {
            gameObject.layer = 2;
            _isHovered = false;
            _isVRProximityHovered = false;
            _isPressedVisual = false;
            _pendingContactCollider = null;
            _pendingContactTimer = 0f;
            _currentScaleFactor = 1f;
            if (_rectTransform != null)
            {
                _rectTransform.localScale = Vector3.one;
            }
            ApplyVisualStateImmediate();
            SyncColliderSize();
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isVRProximityHovered = false;
            _isPressedVisual = false;
            _pendingContactCollider = null;
            _pendingContactTimer = 0f;
            _currentScaleFactor = 1f;
            if (_rectTransform != null)
            {
                _rectTransform.localScale = Vector3.one;
            }
            if (_activePressingFingerCollider != null)
            {
                _activePressingFingerCollider = null;
                _requireFingerExitBeforeNextPress = false;
            }
        }

        public void EnsureVRCollider()
        {
            gameObject.layer = 2;

            if (_rectTransform == null)
                _rectTransform = GetComponent<RectTransform>();

            if (_vrTriggerCollider == null)
                _vrTriggerCollider = GetComponent<BoxCollider>();

            if (_vrTriggerCollider == null)
            {
                _vrTriggerCollider = gameObject.AddComponent<BoxCollider>();
            }

            // Strictly trigger-only so Gorilla Tag's hand physics never treats buttons as climbable platforms
            _vrTriggerCollider.isTrigger = true;
            SyncColliderSize();

            if (MenuManager.Instance != null)
            {
                MenuManager.Instance.IgnoreMenuColliderAgainstPlayerPhysics(_vrTriggerCollider);
            }
        }

        public void SyncColliderSize()
        {
            if (_vrTriggerCollider == null || _rectTransform == null) return;

            _vrTriggerCollider.isTrigger = true;
            Rect r = _rectTransform.rect;
            float width = Mathf.Max(24f, r.width);
            float height = Mathf.Max(24f, r.height);

            _vrTriggerCollider.size = new Vector3(width, height, 20f);
            _vrTriggerCollider.center = new Vector3(
                (0.5f - _rectTransform.pivot.x) * width,
                (0.5f - _rectTransform.pivot.y) * height,
                0f);
        }

        private float GetPressScale()
        {
            return Style == MenuButtonStyle.FramelessIcon ? IconPressPulseScale : CardPressPulseScale;
        }

        private float GetHoverScale()
        {
            return Style == MenuButtonStyle.FramelessIcon ? IconHoverScale : CardHoverElevationScale;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_isPressedVisual)
            {
                _pressedVisualTimer -= dt;
                if (_pressedVisualTimer <= 0f)
                {
                    _isPressedVisual = false;
                }
            }

            UpdateVRFingertipHoverAndIntentionalContact(dt);

            bool anyHover = _isHovered || _isVRProximityHovered || _pendingContactCollider != null;
            Color targetBg = _isPressedVisual ? PressedBgColor : (anyHover ? HoverBgColor : NormalBgColor);
            Color targetBorder = (_isPressedVisual || anyHover) ? HoverBorderColor : NormalBorderColor;
            Color targetIcon = (_isPressedVisual || anyHover) ? HoverIconColor : NormalIconColor;
            float targetScale = _isPressedVisual ? GetPressScale() : (anyHover ? GetHoverScale() : 1.0f);

            float colorLerpT = 1f - Mathf.Exp(-44f * dt);
            float scaleLerpT = 1f - Mathf.Exp(-44f * dt);

            Color nextBg = Color.Lerp(_currentBgColor, targetBg, colorLerpT);
            if (IsColorClose(nextBg, targetBg)) nextBg = targetBg;
            if (!IsColorExact(_currentBgColor, nextBg))
            {
                _currentBgColor = nextBg;
                if (BackgroundImage != null) BackgroundImage.color = _currentBgColor;
            }

            Color nextBorder = Color.Lerp(_currentBorderColor, targetBorder, colorLerpT);
            if (IsColorClose(nextBorder, targetBorder)) nextBorder = targetBorder;
            if (!IsColorExact(_currentBorderColor, nextBorder))
            {
                _currentBorderColor = nextBorder;
                if (BorderImage != null) BorderImage.color = _currentBorderColor;
            }

            Color nextIcon = Color.Lerp(_currentIconColor, targetIcon, colorLerpT);
            if (IsColorClose(nextIcon, targetIcon)) nextIcon = targetIcon;
            if (!IsColorExact(_currentIconColor, nextIcon))
            {
                _currentIconColor = nextIcon;
                if (IconImage != null && Style == MenuButtonStyle.FramelessIcon) IconImage.color = _currentIconColor;
            }

            float nextScale = Mathf.Lerp(_currentScaleFactor, targetScale, scaleLerpT);
            if (Mathf.Abs(nextScale - targetScale) < 0.001f) nextScale = targetScale;
            if (Mathf.Abs(_currentScaleFactor - nextScale) > 0.0001f)
            {
                _currentScaleFactor = nextScale;
                if (_rectTransform != null)
                {
                    _rectTransform.localScale = new Vector3(_currentScaleFactor, _currentScaleFactor, 1f);
                }
            }

            if (_requireFingerExitBeforeNextPress &&
                (_activePressingFingerCollider == null || !_activePressingFingerCollider.enabled || !_activePressingFingerCollider.gameObject.activeInHierarchy))
            {
                _activePressingFingerCollider = null;
                _requireFingerExitBeforeNextPress = false;
            }
        }

        private static bool IsColorClose(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.002f &&
                   Mathf.Abs(a.g - b.g) < 0.002f &&
                   Mathf.Abs(a.b - b.b) < 0.002f &&
                   Mathf.Abs(a.a - b.a) < 0.002f;
        }

        private static bool IsColorExact(Color a, Color b)
        {
            return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
        }

        private void UpdateVRFingertipHoverAndIntentionalContact(float dt)
        {
            _isVRProximityHovered = false;
            if (MenuManager.Instance == null || !MenuManager.Instance.IsOpen ||
                MenuManager.Instance.CurrentActivationMode != MenuActivationMode.VR ||
                _vrTriggerCollider == null)
            {
                _pendingContactCollider = null;
                _pendingContactTimer = 0f;
                return;
            }

            // Walking / Running velocity gate: ignore touches if the pressing hand is swinging faster than 1.6 m/s
            float pressingHandSpeed = MenuManager.Instance.GetOppositeHandSpeedMetersPerSec();
            if (pressingHandSpeed > MaxPressingHandSpeedMetersPerSec)
            {
                _pendingContactCollider = null;
                _pendingContactTimer = 0f;
                return;
            }

            Transform fingertip = MenuManager.Instance.GetOppositeHandFingertipTransform();
            if (fingertip != null)
            {
                Vector3 closest = _vrTriggerCollider.ClosestPoint(fingertip.position);
                float distSq = (fingertip.position - closest).sqrMagnitude;
                if (distSq <= (0.022f * 0.022f))
                {
                    _isVRProximityHovered = true;
                }
            }

            // Advance 0.05s intentional contact hold timer while finger remains inside the button collider
            if (_pendingContactCollider != null)
            {
                if (!_pendingContactCollider.enabled || !_pendingContactCollider.gameObject.activeInHierarchy)
                {
                    _pendingContactCollider = null;
                    _pendingContactTimer = 0f;
                    return;
                }

                if (_requireFingerExitBeforeNextPress || IsOnGlobalCooldown())
                {
                    return;
                }

                _pendingContactTimer += dt;
                if (_pendingContactTimer >= RequiredVRContactHoldSeconds)
                {
                    Collider confirmedCollider = _pendingContactCollider;
                    _pendingContactCollider = null;
                    _pendingContactTimer = 0f;

                    _activePressingFingerCollider = confirmedCollider;
                    _requireFingerExitBeforeNextPress = true;
                    TriggerPress(isVRHandPress: true);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || MenuManager.Instance == null) return;
            if (!MenuManager.Instance.IsOpen || MenuManager.Instance.CurrentActivationMode != MenuActivationMode.VR)
                return;

            if (!MenuManager.Instance.IsValidOppositeHandFingerCollider(other))
                return;

            // Ignore accidental brushes while running or walking fast (handSpeed > 1.6f m/s)
            if (MenuManager.Instance.GetOppositeHandSpeedMetersPerSec() > MaxPressingHandSpeedMetersPerSec)
                return;

            if (_requireFingerExitBeforeNextPress || IsOnGlobalCooldown())
                return;

            // Begin 0.05f second intentional contact check
            _pendingContactCollider = other;
            _pendingContactTimer = 0f;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other == null) return;

            if (other == _pendingContactCollider)
            {
                _pendingContactCollider = null;
                _pendingContactTimer = 0f;
            }

            if (other == _activePressingFingerCollider ||
                (MenuManager.Instance != null && MenuManager.Instance.IsValidOppositeHandFingerCollider(other)))
            {
                _activePressingFingerCollider = null;
                _requireFingerExitBeforeNextPress = false;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
                return;

            float pressScale = GetPressScale();
            _isPressedVisual = true;
            _pressedVisualTimer = 0.15f;
            _currentScaleFactor = pressScale;
            if (_rectTransform != null)
            {
                _rectTransform.localScale = new Vector3(pressScale, pressScale, 1f);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left)
                return;

            if (IsOnGlobalCooldown())
                return;

            TriggerPress(isVRHandPress: false);
        }

        private void TriggerPress(bool isVRHandPress)
        {
            float pressScale = GetPressScale();
            _lastGlobalPressTime = Time.unscaledTime;
            _isPressedVisual = true;
            _pressedVisualTimer = 0.15f;
            _currentScaleFactor = pressScale;
            if (_rectTransform != null)
            {
                _rectTransform.localScale = new Vector3(pressScale, pressScale, 1f);
            }

            if (MenuManager.Instance != null)
            {
                MenuManager.Instance.PlayButtonPressFeedback(isVRHandPress);
            }

            try
            {
                OnPressed?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GorillaPad] Button press callback error: {ex}");
            }
        }

        public void ApplyVisualState()
        {
            ApplyVisualStateImmediate();
        }

        private void ApplyVisualStateImmediate()
        {
            bool anyHover = _isHovered || _isVRProximityHovered;
            _currentBgColor = _isPressedVisual ? PressedBgColor : (anyHover ? HoverBgColor : NormalBgColor);
            _currentBorderColor = (_isPressedVisual || anyHover) ? HoverBorderColor : NormalBorderColor;
            _currentIconColor = (_isPressedVisual || anyHover) ? HoverIconColor : NormalIconColor;

            if (BackgroundImage != null)
            {
                BackgroundImage.color = _currentBgColor;
            }

            if (BorderImage != null)
            {
                BorderImage.color = _currentBorderColor;
            }

            if (IconImage != null && Style == MenuButtonStyle.FramelessIcon)
            {
                IconImage.color = _currentIconColor;
            }
        }
    }
}
