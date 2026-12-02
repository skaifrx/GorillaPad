using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GorillaNetworking;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using UnityEngine.XR;

namespace GorillaPad
{
    public enum MenuActivationMode
    {
        VR,
        PC
    }

    public enum MenuAnchorHand
    {
        Left,
        Right
    }

    public enum MenuPage
    {
        MainMenu = 0,
        RoomInfo = 1,
        MapSettings = 2,
        PlayerChecker = 3,
        Settings = 4,
        AdvancedSettings = 5,
        PlayerAdvancedInfo = 6,
        Friends = 7,
        Pronouns = 8
    }

    public enum MenuIconType
    {
        None,
        ChevronRight,
        PlayerAvatar,
        MapPin,
        LeaveDoor,
        BackArrow,
        SettingsGear,
        SaveDisk,
        MediaPrev,
        MediaPlay,
        MediaPause,
        MediaNext,
        CopyClipboard,
        Checkmark,
        MusicNote
    }

    public struct MenuThemePreset
    {
        public string ConfigKey;
        public string Name;
        public bool IsLightTheme;
        public Color PanelBg;
        public Color PanelBorder;
        public Color CardBg;
        public Color CardHoverBg;
        public Color CardPressBg;
        public Color CardBorder;
        public Color CardGlowBorder;
        public Color AccentIcon;
        public Color Divider;
        public Color PrimaryText;
        public Color SecondaryText;
        public Color DangerBg;
        public Color DangerHoverBg;
        public Color DangerPressBg;
        public Color DangerBorder;
        public Color DangerHoverBorder;
        public Color DangerText;
        public string PrimaryHex;
        public string SecondaryHex;
        public string SuccessHex;
    }

    /// <summary>
    /// Core UI &amp; Input Manager for "GorillaPad" (v1.0.0) by skaifrx.
    /// Clean, flat, matte Apple / Linear-inspired UI with crisp 1px borders.
    /// </summary>
    public class MenuManager : MonoBehaviour
    {
        public static MenuManager Instance { get; private set; }

        private enum SettingsTab
        {
            General = 0,
            Visuals = 1,
            Controls = 2,
            Pronouns = 3
        }

        // =====================================================================
        // 1. Minimalist Matte Color Palette (Dark Default / Light / Classic)
        // =====================================================================
        public static readonly Color PrimaryTextColor   = new Color(0.973f, 0.980f, 0.988f, 1.00f); // #F8FAFC
        public static readonly Color SecondaryTextColor = new Color(0.557f, 0.584f, 0.620f, 1.00f); // #8E959E
        public static readonly Color LeaveBgColor       = new Color(0.155f, 0.082f, 0.092f, 0.98f);
        public static readonly Color LeaveHoverBgColor  = new Color(0.220f, 0.105f, 0.118f, 0.99f);
        public static readonly Color LeaveBorderColor   = new Color(0.380f, 0.165f, 0.185f, 0.94f);
        public static readonly Color LeaveTextColor     = new Color(0.940f, 0.620f, 0.640f, 1.00f);
        public static readonly Color TextOutlineColor   = new Color(0.000f, 0.000f, 0.000f, 0.85f);

        public static readonly MenuThemePreset[] ThemePresets = new MenuThemePreset[]
        {
            // 0: Dark (New Default — Clean neutral matte dark surfaces with subtle 1px borders)
            new MenuThemePreset
            {
                ConfigKey         = "Dark",
                Name              = "Dark",
                IsLightTheme      = false,
                PanelBg           = new Color(0.067f, 0.071f, 0.086f, 0.99f), // #111216
                PanelBorder       = new Color(0.145f, 0.157f, 0.188f, 0.96f), // #252830
                CardBg            = new Color(0.094f, 0.102f, 0.125f, 0.98f), // #181A20
                CardHoverBg       = new Color(0.125f, 0.137f, 0.169f, 0.99f), // #20232B
                CardPressBg       = new Color(0.153f, 0.169f, 0.208f, 1.00f), // #272B35
                CardBorder        = new Color(0.149f, 0.161f, 0.196f, 0.96f), // #262932
                CardGlowBorder    = new Color(0.260f, 0.285f, 0.345f, 0.98f),
                AccentIcon        = new Color(0.710f, 0.735f, 0.785f, 0.96f),
                Divider           = new Color(0.141f, 0.153f, 0.188f, 0.94f),
                PrimaryText       = new Color(0.973f, 0.980f, 0.988f, 1.00f),
                SecondaryText     = new Color(0.560f, 0.588f, 0.630f, 1.00f),
                DangerBg          = new Color(0.155f, 0.082f, 0.092f, 0.98f),
                DangerHoverBg     = new Color(0.220f, 0.105f, 0.118f, 0.99f),
                DangerPressBg     = new Color(0.300f, 0.130f, 0.148f, 1.00f),
                DangerBorder      = new Color(0.380f, 0.165f, 0.185f, 0.94f),
                DangerHoverBorder = new Color(0.720f, 0.300f, 0.340f, 1.00f),
                DangerText        = new Color(0.940f, 0.620f, 0.640f, 1.00f),
                PrimaryHex        = "#F8FAFC",
                SecondaryHex      = "#8E959E",
                SuccessHex        = "#3EF785"
            },
            // 1: Light (Clean matte light surfaces with dark text & subtle slate borders)
            new MenuThemePreset
            {
                ConfigKey         = "Light",
                Name              = "Light",
                IsLightTheme      = true,
                PanelBg           = new Color(0.949f, 0.957f, 0.973f, 0.99f), // #F2F4F8
                PanelBorder       = new Color(0.780f, 0.808f, 0.855f, 0.98f), // #C7CEDB
                CardBg            = new Color(1.000f, 1.000f, 1.000f, 0.99f), // #FFFFFF
                CardHoverBg       = new Color(0.902f, 0.922f, 0.949f, 0.99f), // #E6EBF2
                CardPressBg       = new Color(0.847f, 0.875f, 0.914f, 1.00f), // #D8DFE9
                CardBorder        = new Color(0.812f, 0.839f, 0.882f, 0.98f), // #CFD6E1
                CardGlowBorder    = new Color(0.450f, 0.505f, 0.590f, 0.98f),
                AccentIcon        = new Color(0.200f, 0.255f, 0.333f, 0.96f),
                Divider           = new Color(0.835f, 0.863f, 0.902f, 0.95f),
                PrimaryText       = new Color(0.067f, 0.094f, 0.153f, 1.00f), // #111827
                SecondaryText     = new Color(0.322f, 0.376f, 0.443f, 1.00f), // #526071
                DangerBg          = new Color(0.992f, 0.922f, 0.929f, 0.99f),
                DangerHoverBg     = new Color(0.976f, 0.855f, 0.867f, 1.00f),
                DangerPressBg     = new Color(0.950f, 0.785f, 0.800f, 1.00f),
                DangerBorder      = new Color(0.875f, 0.625f, 0.650f, 0.96f),
                DangerHoverBorder = new Color(0.750f, 0.320f, 0.360f, 1.00f),
                DangerText        = new Color(0.660f, 0.130f, 0.175f, 1.00f),
                PrimaryHex        = "#111827",
                SecondaryHex      = "#526071",
                SuccessHex        = "#0D9448"
            },
            // 2: Midnight OLED (True pure black background with subtle borders)
            new MenuThemePreset
            {
                ConfigKey         = "MidnightOLED",
                Name              = "Midnight OLED",
                IsLightTheme      = false,
                PanelBg           = new Color(0.000f, 0.000f, 0.000f, 0.995f), // #000000
                PanelBorder       = new Color(0.114f, 0.122f, 0.153f, 0.96f),  // #1D1F27
                CardBg            = new Color(0.039f, 0.043f, 0.055f, 0.99f),  // #0A0B0E
                CardHoverBg       = new Color(0.075f, 0.082f, 0.106f, 0.99f),  // #13151B
                CardPressBg       = new Color(0.110f, 0.122f, 0.153f, 1.00f),  // #1C1F27
                CardBorder        = new Color(0.114f, 0.122f, 0.153f, 0.96f),  // #1D1F27
                CardGlowBorder    = new Color(0.220f, 0.240f, 0.295f, 0.98f),
                AccentIcon        = new Color(0.722f, 0.753f, 0.800f, 0.96f),
                Divider           = new Color(0.098f, 0.106f, 0.133f, 0.94f),
                PrimaryText       = new Color(0.973f, 0.980f, 0.988f, 1.00f),
                SecondaryText     = new Color(0.545f, 0.576f, 0.624f, 1.00f),
                DangerBg          = new Color(0.130f, 0.060f, 0.070f, 0.99f),
                DangerHoverBg     = new Color(0.195f, 0.085f, 0.100f, 0.99f),
                DangerPressBg     = new Color(0.270f, 0.110f, 0.130f, 1.00f),
                DangerBorder      = new Color(0.350f, 0.140f, 0.165f, 0.94f),
                DangerHoverBorder = new Color(0.680f, 0.270f, 0.310f, 1.00f),
                DangerText        = new Color(0.940f, 0.620f, 0.640f, 1.00f),
                PrimaryHex        = "#F8FAFC",
                SecondaryHex      = "#8B939F",
                SuccessHex        = "#3EF785"
            },
            // 3: Nordic Slate (Cool deep blue-grey slate surfaces with soft ice-blue accents)
            new MenuThemePreset
            {
                ConfigKey         = "NordicSlate",
                Name              = "Nordic Slate",
                IsLightTheme      = false,
                PanelBg           = new Color(0.063f, 0.082f, 0.110f, 0.99f), // #10151C
                PanelBorder       = new Color(0.153f, 0.208f, 0.282f, 0.96f), // #273548
                CardBg            = new Color(0.086f, 0.118f, 0.161f, 0.98f), // #161E29
                CardHoverBg       = new Color(0.118f, 0.161f, 0.220f, 0.99f), // #1E2938
                CardPressBg       = new Color(0.149f, 0.204f, 0.278f, 1.00f), // #263447
                CardBorder        = new Color(0.153f, 0.208f, 0.282f, 0.96f), // #273548
                CardGlowBorder    = new Color(0.290f, 0.396f, 0.522f, 0.98f), // #4A6585
                AccentIcon        = new Color(0.557f, 0.706f, 0.851f, 0.96f), // #8EB4D9 ice-blue
                Divider           = new Color(0.122f, 0.169f, 0.227f, 0.94f), // #1F2B3A
                PrimaryText       = new Color(0.945f, 0.969f, 0.992f, 1.00f),
                SecondaryText     = new Color(0.557f, 0.635f, 0.725f, 1.00f),
                DangerBg          = new Color(0.165f, 0.086f, 0.106f, 0.98f),
                DangerHoverBg     = new Color(0.225f, 0.112f, 0.135f, 0.99f),
                DangerPressBg     = new Color(0.295f, 0.140f, 0.168f, 1.00f),
                DangerBorder      = new Color(0.380f, 0.175f, 0.210f, 0.94f),
                DangerHoverBorder = new Color(0.700f, 0.310f, 0.360f, 1.00f),
                DangerText        = new Color(0.950f, 0.640f, 0.675f, 1.00f),
                PrimaryHex        = "#F1F7FD",
                SecondaryHex      = "#8EA2B9",
                SuccessHex        = "#4EE89B"
            },
            // 4: Forest Moss (Subtle dark earthy green-tinted slate inspired by Gorilla Tag Forest)
            new MenuThemePreset
            {
                ConfigKey         = "ForestMoss",
                Name              = "Forest Moss",
                IsLightTheme      = false,
                PanelBg           = new Color(0.059f, 0.082f, 0.067f, 0.99f), // #0F1511
                PanelBorder       = new Color(0.141f, 0.204f, 0.161f, 0.96f), // #243429
                CardBg            = new Color(0.082f, 0.118f, 0.094f, 0.98f), // #151E18
                CardHoverBg       = new Color(0.114f, 0.161f, 0.129f, 0.99f), // #1D2921
                CardPressBg       = new Color(0.145f, 0.204f, 0.165f, 1.00f), // #25342A
                CardBorder        = new Color(0.141f, 0.204f, 0.161f, 0.96f), // #243429
                CardGlowBorder    = new Color(0.263f, 0.400f, 0.306f, 0.98f), // #43664E
                AccentIcon        = new Color(0.518f, 0.702f, 0.573f, 0.96f), // #84B392 moss
                Divider           = new Color(0.118f, 0.169f, 0.133f, 0.94f), // #1E2B22
                PrimaryText       = new Color(0.945f, 0.976f, 0.953f, 1.00f),
                SecondaryText     = new Color(0.545f, 0.635f, 0.573f, 1.00f),
                DangerBg          = new Color(0.165f, 0.086f, 0.094f, 0.98f),
                DangerHoverBg     = new Color(0.225f, 0.110f, 0.122f, 0.99f),
                DangerPressBg     = new Color(0.295f, 0.138f, 0.152f, 1.00f),
                DangerBorder      = new Color(0.380f, 0.172f, 0.190f, 0.94f),
                DangerHoverBorder = new Color(0.700f, 0.305f, 0.345f, 1.00f),
                DangerText        = new Color(0.945f, 0.630f, 0.650f, 1.00f),
                PrimaryHex        = "#F1F9F3",
                SecondaryHex      = "#8BA292",
                SuccessHex        = "#5CE89A"
            },
            // 5: Classic (Previous deep charcoal #0D0E11 look)
            new MenuThemePreset
            {
                ConfigKey         = "Classic",
                Name              = "Classic",
                IsLightTheme      = false,
                PanelBg           = new Color(0.051f, 0.055f, 0.067f, 0.99f), // #0D0E11
                PanelBorder       = new Color(0.137f, 0.149f, 0.180f, 0.96f), // #23262E
                CardBg            = new Color(0.082f, 0.090f, 0.110f, 0.98f), // #15171C
                CardHoverBg       = new Color(0.110f, 0.122f, 0.149f, 0.99f), // #1C1F26
                CardPressBg       = new Color(0.137f, 0.153f, 0.188f, 1.00f), // #232730
                CardBorder        = new Color(0.137f, 0.149f, 0.180f, 0.96f), // #23262E
                CardGlowBorder    = new Color(0.235f, 0.255f, 0.305f, 0.98f),
                AccentIcon        = new Color(0.620f, 0.655f, 0.710f, 0.96f),
                Divider           = new Color(0.130f, 0.141f, 0.172f, 0.94f),
                PrimaryText       = new Color(0.973f, 0.980f, 0.988f, 1.00f),
                SecondaryText     = new Color(0.557f, 0.584f, 0.620f, 1.00f),
                DangerBg          = new Color(0.155f, 0.082f, 0.092f, 0.98f),
                DangerHoverBg     = new Color(0.220f, 0.105f, 0.118f, 0.99f),
                DangerPressBg     = new Color(0.300f, 0.130f, 0.148f, 1.00f),
                DangerBorder      = new Color(0.380f, 0.165f, 0.185f, 0.94f),
                DangerHoverBorder = new Color(0.720f, 0.300f, 0.340f, 1.00f),
                DangerText        = new Color(0.940f, 0.620f, 0.640f, 1.00f),
                PrimaryHex        = "#F8FAFC",
                SecondaryHex      = "#8E959E",
                SuccessHex        = "#3EF785"
            }
        };

        // Panel Base Dimensions & Dynamic Media Height Expansion
        private const float PanelWidth = 576f;
        private const float CompactMainMenuHeight = 328f;
        private const float SubPagePanelHeight = 464f;
        private const float ExpandedPanelHeight = 528f;
        private const float BaseVRWorldScale = 0.00039f; // Compact wrist-mounted default VR baseline

        private float _currentPanelHeight = CompactMainMenuHeight;
        private float _mediaSectionAlpha = 0f;

        // Opposite-Hand Velocity Tracking (Prevent accidental button presses while running/walking)
        private Vector3 _lastOppositeFingertipPos;
        private bool _hasLastOppositeFingertipPos;
        private float _smoothedOppositeHandSpeed;
        private float _physicsIgnoreRefreshTimer;

        // Active Theme State
        private MenuThemePreset _activeTheme;
        public Color CurrentThemeAccentColor => _activeTheme.AccentIcon;

        // Tracked UI Elements for Live Theme Restyling
        private Image _mainPanelBgImage;
        private Image _mainPanelBorderImage;
        private Image _headerDividerImage;
        private Image _roomCodePillBgImage;
        private Image _roomCodePillBorderImage;
        private Image _settingsScaleCardBgImage;
        private Image _settingsScaleCardBorderImage;
        private readonly List<MenuButton> _allThemedButtons = new List<MenuButton>(96);
        private readonly List<Image> _allThemedIcons = new List<Image>(64);
        private readonly List<Image> _primaryThemedIcons = new List<Image>(16);
        private readonly List<MenuButton> _framelessMediaButtons = new List<MenuButton>(4);
        private readonly List<MenuButton> _dangerButtons = new List<MenuButton>(4);
        private readonly List<TMP_Text> _dangerTexts = new List<TMP_Text>(4);
        private readonly List<Image> _dangerIcons = new List<Image>(4);
        private readonly List<TMP_Text> _allMenuTmpTexts = new List<TMP_Text>(128);
        private readonly List<TMP_Text> _primaryThemedTexts = new List<TMP_Text>(96);
        private readonly List<TMP_Text> _secondaryThemedTexts = new List<TMP_Text>(48);
        private readonly List<Image> _marqueeEdgeFadeImages = new List<Image>(6);
        private readonly List<Image> _themedCardsBg = new List<Image>(16);
        private readonly List<Image> _themedCardsBorder = new List<Image>(16);

        // Screen 1: Expandable Frameless Media Control Widget References
        private GameObject _mediaWidgetRoot;
        private CanvasGroup _mediaWidgetCanvasGroup;
        private Image _mediaAmbientGlowImage;
        private Image _mediaAlbumCoverImage;
        private MarqueeText _mediaTitleMarquee;
        private MarqueeText _mediaAlbumMarquee;
        private MarqueeText _mediaArtistMarquee;
        private Image _mediaPlayPauseIconImage;

        // Main Menu Friends notification dot
        private GameObject _mainMenuFriendsBadgeDot;

        // Tabbed Settings Screen UI References
        private SettingsTab _activeSettingsTab = SettingsTab.General;
        private readonly MenuButton[] _settingsTabButtons = new MenuButton[4];
        private readonly TextMeshProUGUI[] _settingsTabLabels = new TextMeshProUGUI[4];
        private readonly GameObject[] _settingsTabRoots = new GameObject[4];
        private TextMeshProUGUI _settingsSfxToggleLabel;
        private TextMeshProUGUI _settingsFriendColorLabel;
        private TextMeshProUGUI _settingsRgbToggleLabel;
        private TextMeshProUGUI _settingsClockFormatLabel;
        private TextMeshProUGUI _settingsMenuTriggerLabel;
        private TextMeshProUGUI _settingsScaleValueLabel;
        private readonly MenuButton[] _themeOptionButtons = new MenuButton[6];
        private readonly TextMeshProUGUI[] _themeOptionLabels = new TextMeshProUGUI[6];

        // Header Media Toggle Button, Settings Gear Button, Battery Indicator & Clock References
        private GameObject _headerMediaButtonObj;
        private MenuButton _headerMediaButton;
        private Image _headerMediaIconImage;
        private GameObject _headerSettingsButtonObj;
        private GameObject _headerBatteryGroupObj;
        private Image _headerBatteryOutlineImg;
        private Image _headerBatteryFillImg;
        private RectTransform _headerBatteryFillRect;
        private TextMeshProUGUI _headerBatteryText;
        private float _batteryPollTimer;
        private bool _hasValidHeadsetBattery;
        private float _cachedHeadsetBattery = -1f;
        private float _rainbowTitleAnimTimer;
        private Vector3[][] _headerTitleBaseVertices;
        private float _lastAppliedPanelHeight = -1f;
        private float _lastAppliedMediaAlpha = -1f;
        private int _lastClockHour = -1;
        private int _lastClockMinute = -1;
        private int _lastClockSecond = -1;
        private bool _lastClock24H;
        private int _lastDisplayedFps = -1;
        private int _lastDisplayedPing = -1;
        private Color _lastAppliedAmbientGlowColor = new Color(-1f, -1f, -1f, -1f);
        private readonly List<VRRig> _alertRigsBuffer = new List<VRRig>(24);

        // Cached OpenVR / OVRPlugin Reflection for Headset Battery
        private bool _checkedOpenVrBatteryReflection;
        private MethodInfo _openVrGetSystemPropFloat;
        private MethodInfo _openVrGetSystemPropBool;
        private PropertyInfo _openVrSystemProp;
        private Type _openVrPropErrorType;
        private bool _checkedOvrBatteryReflection;
        private PropertyInfo _ovrInitializedProp;
        private PropertyInfo _ovrHmdPresentProp;
        private PropertyInfo _ovrBatteryLevelProp;
        private readonly List<UnityEngine.XR.InputDevice> _xrHeadDevicesBuffer = new List<UnityEngine.XR.InputDevice>(2);

        private RectTransform _clockHeroRect;
        private RectTransform _clockHourHandRect;
        private RectTransform _clockMinuteHandRect;
        private TextMeshProUGUI _clockDigitalTmp;
        private string _lastClockText = string.Empty;
        private Sprite _analogClockFaceSprite;
        private Sprite _clockHandSprite;
        private Sprite _batteryOutlineSprite;

        // Room Info 2-Page Pagination (>10 Players)
        private int _roomInfoPageIndex;
        private GameObject _roomPrevPageBtnObj;
        private GameObject _roomNextPageBtnObj;
        private TextMeshProUGUI _roomPageIndicatorTmp;

        // Room Info Mute All, Save Room Info, Save Player Info & Locate/Track References
        private MenuButton _roomMuteAllButton;
        private TextMeshProUGUI _roomMuteAllButtonLabel;
        private MenuButton _saveRoomInfoButton;
        private TextMeshProUGUI _saveRoomInfoButtonLabel;
        private Coroutine _saveFeedbackCoroutine;
        private MenuButton _savePlayerInfoButton;
        private TextMeshProUGUI _savePlayerInfoButtonLabel;
        private Coroutine _savePlayerFeedbackCoroutine;
        private TextMeshProUGUI _locateTrackButtonLabel;
        private MenuButton _addFriendButton;
        private TextMeshProUGUI _addFriendButtonLabel;

        // Through-Wall Locate/Track Green Beacon
        private GameObject _trackedBeaconObject;
        private Renderer _trackedBeaconRenderer;
        private VRRig _trackedPlayerRig;

        // Header RGB Rainbow Title & Lobby/Creator/Friend Audio Alerts
        private TextMeshProUGUI _headerTitleTmp;
        private bool _wasRgbTitleActiveLastFrame;
        private AudioClip _roomJoinChimeClip;
        private AudioClip _creatorAlertChimeClip;
        private AudioClip _friendRequestChimeClip;
        private bool _wasInPhotonRoom;
        private string _lastAlertedRoomName = string.Empty;
        private float _lobbyAlertPollTimer;
        private float _creatorAlertDelayTimer = -1f;
        private readonly HashSet<int> _alertedCreatorRigIds = new HashSet<int>();

        // Font System (Default Modern OS Font + Gorilla Tag Native Font Switcher)
        private Font _osUiFont;
        private Font _osMonoFont;
        private TMP_FontAsset _modernUiFontAsset;
        private TMP_FontAsset _modernMonoFontAsset;
        private TMP_FontAsset _gorillaTagFontAsset;
        private Font _gorillaTagLegacyFont;
        private readonly HashSet<TMP_Text> _monospaceTexts = new HashSet<TMP_Text>();

        // Synthesized UI Audio & Chimes
        private AudioSource _uiAudioSource;
        private AudioClip _menuOpenChimeClip;
        private AudioClip _menuCloseChimeClip;
        private AudioClip _saveConfirmChimeClip;
        private AudioClip _buttonTapFallbackClip;

        // VR Activation State (3x Tap, 2x Tap, Hold 1s)
        private const float MultiTapWindowSeconds = 0.65f;
        private const float HoldActivationSeconds = 1.00f;

        private readonly List<float> _leftYPressTimestamps = new List<float>(4);
        private readonly List<float> _rightBPressTimestamps = new List<float>(4);
        private bool _wasLeftYHeld;
        private bool _wasRightBHeld;
        private float _leftYHoldTimer;
        private float _rightBHoldTimer;
        private bool _leftYHoldTriggered;
        private bool _rightBHoldTriggered;

        // State
        public bool IsOpen { get; private set; }
        public MenuActivationMode CurrentActivationMode { get; private set; } = MenuActivationMode.PC;
        public MenuAnchorHand AnchoredHand { get; private set; } = MenuAnchorHand.Left;
        public MenuPage CurrentPage { get; private set; } = MenuPage.MainMenu;

        // Smooth Snappy Menu Animations
        private float _openAnimProgress;
        private const float OpenCloseDurationSeconds = 0.16f;
        private const float ClosedScaleRatio = 0.91f;
        private const float PageTransitionDuration = 0.09f;
        private const float PageSlidePixels = 4f;
        private bool _snapVRPoseNextFrame = true;
        private CanvasGroup _mainPanelCanvasGroup;
        private Coroutine _pageTransitionCoroutine;

        // Cursor State Preservation for PC Mode
        private CursorLockMode _savedCursorLockMode = CursorLockMode.Locked;
        private bool _savedCursorVisible;
        private bool _cursorOverriddenByMenu;

        // 1:1 Opposite-Hand Index Fingertip Trigger Colliders
        private SphereCollider _leftIndexFingertipCollider;
        private SphereCollider _rightIndexFingertipCollider;

        // Root UI References
        private GameObject _canvasObject;
        private Canvas _canvas;
        private CanvasScaler _canvasScaler;
        private GraphicRaycaster _graphicRaycaster;
        private RectTransform _panelRect;

        // Header & Footer Shared Elements
        private GameObject _backButtonObject;
        private RectTransform _titleRect;
        private TextMeshProUGUI _fpsCounterText;
        private TextMeshProUGUI _pingCounterText;
        private float _smoothedDeltaTime = 0.0111f;
        private float _footerRefreshTimer;

        // Page Containers & CanvasGroups
        private GameObject _pageMainMenu;
        private GameObject _pageRoomInfo;
        private GameObject _pageMapSettings;
        private GameObject _pagePlayerChecker;

        // Map Settings UI References
        private TextMeshProUGUI _mapLeavesLabel;
        private TextMeshProUGUI _mapTimeOfDayLabel;
        private TextMeshProUGUI _mapWeatherLabel;
        private GameObject _pageSettings;
        private GameObject _pageAdvancedSettings;
        private GameObject _pagePlayerAdvancedInfo;
        private GameObject _pageFriends;
        private GameObject _pagePronouns;

        // Wristwatch hologram pose follow (body-delta compensated, optional smoothing)
        private static readonly Vector3 WristWatchBaseLocalOffset = new Vector3(0f, 0.145f, -0.115f);
        private const float WristMinClearanceMeters = 0.195f;
        private const float PosSmoothSpeed = 28f;
        private Vector3 _lastBodyPos;
        private bool _hasLastBodyPos;

        // Advanced Settings UI references
        private TextMeshProUGUI _advSmoothPosLabel;
        private TextMeshProUGUI _advSmoothRotLabel;
        private readonly TextMeshProUGUI[] _advPosValueLabels = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _advRotValueLabels = new TextMeshProUGUI[3];
        private readonly List<Image> _advValueCardBgs = new List<Image>(8);
        private readonly List<Image> _advValueCardBorders = new List<Image>(8);
        private readonly Dictionary<MenuPage, GameObject> _pageObjects = new Dictionary<MenuPage, GameObject>(9);
        private readonly Dictionary<MenuPage, CanvasGroup> _pageCanvasGroups = new Dictionary<MenuPage, CanvasGroup>(9);
        private readonly Dictionary<MenuPage, RectTransform> _pageRects = new Dictionary<MenuPage, RectTransform>(9);

        // Screen 3: Room Info Dynamic References
        private TextMeshProUGUI _roomHeaderCodeText;
        private TextMeshProUGUI _roomGameModeSubText;
        private readonly PlayerSlotUI[] _playerSlots = new PlayerSlotUI[20];
        private float _roomInfoRefreshTimer;

        // Screen 5: Player Checker Dynamic References
        private TextMeshProUGUI _checkerNameText;
        private TextMeshProUGUI _checkerUserIdText;
        private TextMeshProUGUI _checkerCreatedDateText;
        private TextMeshProUGUI _checkerColorCodeText;
        private TextMeshProUGUI _checkerPronounsText;
        private TextMeshProUGUI _checkerBadgesText;
        private Image _checkerColorPreviewBox;
        private Image _checkerColorPreviewGlow;
        private PlayerCheckerData _currentInspectedPlayer;

        // Screen 7: player.advanced.info Dynamic References
        private TextMeshProUGUI _advBadgesText;
        private readonly Dictionary<string, TextMeshProUGUI> _advAccessoryCountTexts =
            new Dictionary<string, TextMeshProUGUI>(12, StringComparer.Ordinal);
        private readonly List<Image> _advTableDividers = new List<Image>(6);

        // Screen 8: Friends Page UI References
        private enum FriendsRequestTab { Incoming = 0, Outgoing = 1 }
        private FriendsRequestTab _activeFriendsTab = FriendsRequestTab.Incoming;
        private int _friendsRequestPageIndex;
        private int _friendsListPageIndex;
        private GameObject _friendsMainContentRoot;
        private GameObject _friendsConfirmOverlayRoot;
        private TextMeshProUGUI _friendsConfirmNameText;
        private string _pendingRemoveFriendUserId;
        private MenuButton _friendsIncomingTabBtn;
        private MenuButton _friendsOutgoingTabBtn;
        private TextMeshProUGUI _friendsIncomingTabLabel;
        private TextMeshProUGUI _friendsOutgoingTabLabel;
        private TextMeshProUGUI _friendsRequestsEmptyText;
        private GameObject _friendsReqPrevBtnObj;
        private GameObject _friendsReqNextBtnObj;
        private TextMeshProUGUI _friendsReqPageIndicator;
        private TextMeshProUGUI _friendsListHeaderTmp;
        private TextMeshProUGUI _friendsListEmptyText;
        private GameObject _friendsListPrevBtnObj;
        private GameObject _friendsListNextBtnObj;
        private TextMeshProUGUI _friendsListPageIndicator;
        private readonly FriendRequestSlotUI[] _friendRequestSlots = new FriendRequestSlotUI[2];
        private readonly FriendListSlotUI[] _friendListSlots = new FriendListSlotUI[6];

        // Screen 9: Pronouns Page UI References
        private int _pronounsPageIndex;
        private TextMeshProUGUI _pronounsCurrentStatusLabel;
        private TextMeshProUGUI _pronounsPageIndicatorTmp;
        private GameObject _pronounsPrevBtnObj;
        private GameObject _pronounsNextBtnObj;
        private readonly PronounSlotUI[] _pronounSlots = new PronounSlotUI[15];

        // Cached High-DPI Procedural Sprites (256x256 at 2x PPU Multiplier)
        private const float HighDpiSliceMultiplier = 2.0f;
        private Sprite _roundedPanelFillSprite;
        private Sprite _roundedPanelBorderSprite;
        private Sprite _roundedCardFillSprite;
        private Sprite _roundedCardBorderSprite;
        private Sprite _roundedPillFillSprite;
        private Sprite _roundedPillBorderSprite;
        private Sprite _roundedCoverBlackOutlineSprite;
        private Sprite _circleFillSprite;
        private Sprite _circleBorderSprite;
        private Sprite _radialAmbientGlowSprite;
        private Sprite _leftEdgeFadeSprite;
        private Sprite _rightEdgeFadeSprite;
        private readonly Dictionary<MenuIconType, Sprite> _iconSprites = new Dictionary<MenuIconType, Sprite>();

        private struct PlayerSlotUI
        {
            public GameObject RootObject;
            public RectTransform Rect;
            public TextMeshProUGUI NameLabel;
            public MenuButton Button;
            public Player AssignedPlayer;
        }

        private struct FriendRequestSlotUI
        {
            public GameObject RowObject;
            public TextMeshProUGUI NameLabel;
            public GameObject AcceptBtnObj;
            public GameObject DeclineBtnObj;
            public GameObject CancelBtnObj;
            public string TargetUserId;
        }

        private struct FriendListSlotUI
        {
            public GameObject RootObject;
            public MenuButton Button;
            public TextMeshProUGUI NameLabel;
            public string FriendUserId;
            public string FriendName;
        }

        private struct PronounSlotUI
        {
            public GameObject RootObject;
            public MenuButton Button;
            public TextMeshProUGUI Label;
            public string PronounValue;
        }

        private void Awake()
        {
            Instance = this;
            ConfigManager.Load();
            FriendsManager.Load();

            int initialTheme = Mathf.Clamp(ConfigManager.ThemeIndex, 0, ThemePresets.Length - 1);
            _activeTheme = ThemePresets[initialTheme];

            _currentPanelHeight = ConfigManager.MediaControlEnabled ? ExpandedPanelHeight : CompactMainMenuHeight;
            _mediaSectionAlpha = ConfigManager.MediaControlEnabled ? 1f : 0f;

            InitializeUIAudioAndChimes();
            BuildFontAssetsAndCacheGorillaFont();
            GenerateProceduralSpritesAndIcons();
            EnsureEventSystemAvailable();
            BuildCompleteMenuHierarchy();
            ApplyFontsAcrossAllUIElements();

            ApplyTheme(ConfigManager.ThemeIndex, saveToDisk: false);
            ApplyImmediateScaleTransform();
            SyncMediaWidgetFromController();
            EnforceNonSolidMenuPhysics();

            if (MediaController.Instance != null)
            {
                MediaController.Instance.OnMediaStateChanged += SyncMediaWidgetFromController;
            }

            // Start closed
            IsOpen = false;
            _openAnimProgress = 0f;
            if (_panelRect != null)
            {
                _panelRect.localScale = Vector3.zero;
            }
            if (_mainPanelCanvasGroup != null)
            {
                _mainPanelCanvasGroup.alpha = 0f;
            }
            if (_canvasObject != null)
            {
                _canvasObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            FriendsManager.OnFriendRequestReceived += HandleFriendRequestReceived;
            FriendsManager.OnFriendsStateChanged += HandleFriendsStateChanged;
            FriendsManager.OnPlayerCustomPropsUpdated += HandlePlayerCustomPropsUpdated;
        }

        private void OnDisable()
        {
            FriendsManager.OnFriendRequestReceived -= HandleFriendRequestReceived;
            FriendsManager.OnFriendsStateChanged -= HandleFriendsStateChanged;
            FriendsManager.OnPlayerCustomPropsUpdated -= HandlePlayerCustomPropsUpdated;
        }

        private void HandleFriendRequestReceived(string userId, string senderName)
        {
            PlayFriendRequestChime();
            HandleFriendsStateChanged();
        }

        private void HandleFriendsStateChanged()
        {
            RefreshMainMenuFriendsBadge();
            if (!IsOpen) return;

            if (CurrentPage == MenuPage.Friends)
            {
                RefreshFriendsScreen();
            }
            else if (CurrentPage == MenuPage.PlayerChecker)
            {
                RefreshPlayerCheckerScreen();
            }
        }

        private void HandlePlayerCustomPropsUpdated(Player targetPlayer)
        {
            if (!IsOpen || targetPlayer == null) return;

            if (CurrentPage == MenuPage.PlayerChecker &&
                _currentInspectedPlayer != null &&
                ((_currentInspectedPlayer.PhotonPlayer != null && _currentInspectedPlayer.PhotonPlayer.ActorNumber == targetPlayer.ActorNumber) ||
                 (!string.IsNullOrEmpty(targetPlayer.UserId) && string.Equals(_currentInspectedPlayer.UserId, targetPlayer.UserId, StringComparison.OrdinalIgnoreCase))))
            {
                _currentInspectedPlayer = RoomInfoExporter.InspectPlayer(targetPlayer);
                RefreshPlayerCheckerScreen();
            }
        }

        private void Update()
        {
            PollVRAndPCActivationInputs();
            UpdateLobbyJoinAndCreatorAlerts();
            UpdateTrackedPlayerBeacon();

            bool canvasActive = _canvasObject != null && _canvasObject.activeSelf;
            if (!IsOpen && !canvasActive)
            {
                return;
            }

            UpdateMenuScaleAndAttachment();

            if (!IsOpen)
            {
                return;
            }

            UpdateSmoothedFpsAndFooter();
            UpdateDynamicHeightAndMediaFade();
            EnsureVRFingerTriggerColliders();
            UpdateOppositeHandVelocityTracking();
            UpdateRainbowHeaderTitle();
            UpdateHeaderClock(forceLayoutRebuild: false);
            UpdateHeaderBatteryIndicator();

            if (CurrentActivationMode == MenuActivationMode.VR)
            {
                _physicsIgnoreRefreshTimer -= Time.unscaledDeltaTime;
                if (_physicsIgnoreRefreshTimer <= 0f)
                {
                    _physicsIgnoreRefreshTimer = 2.0f;
                    EnforceNonSolidMenuPhysics();
                }
            }

            if (MediaController.Instance != null)
            {
                if (_mediaAmbientGlowImage != null)
                {
                    Color glow = MediaController.Instance.SmoothedAmbientGlowColor;
                    glow.a = Mathf.Min(glow.a, _activeTheme.IsLightTheme ? 0.14f : 0.24f);
                    if (Mathf.Abs(glow.r - _lastAppliedAmbientGlowColor.r) > 0.002f ||
                        Mathf.Abs(glow.g - _lastAppliedAmbientGlowColor.g) > 0.002f ||
                        Mathf.Abs(glow.b - _lastAppliedAmbientGlowColor.b) > 0.002f ||
                        Mathf.Abs(glow.a - _lastAppliedAmbientGlowColor.a) > 0.002f)
                    {
                        _lastAppliedAmbientGlowColor = glow;
                        _mediaAmbientGlowImage.color = glow;
                    }
                }

                if (_mediaPlayPauseIconImage != null)
                {
                    MenuIconType desiredIcon = MediaController.Instance.IsPlaying ? MenuIconType.MediaPause : MenuIconType.MediaPlay;
                    if (_iconSprites.TryGetValue(desiredIcon, out Sprite desiredSprite) && _mediaPlayPauseIconImage.sprite != desiredSprite)
                    {
                        _mediaPlayPauseIconImage.sprite = desiredSprite;
                    }
                }
            }

            if (CurrentPage == MenuPage.RoomInfo)
            {
                _roomInfoRefreshTimer -= Time.unscaledDeltaTime;
                if (_roomInfoRefreshTimer <= 0f)
                {
                    _roomInfoRefreshTimer = 0.5f;
                    RefreshRoomInfoScreen();
                }
            }

            if (CurrentActivationMode == MenuActivationMode.PC)
            {
                if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
        }

        // =====================================================================
        // 2. UI Sound Effects, Synthesized Chimes & Controller Haptics
        // =====================================================================
        private void InitializeUIAudioAndChimes()
        {
            try
            {
                _uiAudioSource = gameObject.AddComponent<AudioSource>();
                _uiAudioSource.playOnAwake = false;
                _uiAudioSource.loop = false;
                _uiAudioSource.spatialBlend = 0f;
                _uiAudioSource.volume = 0.24f;

                _menuOpenChimeClip = SynthesizeTwoToneChime("GorillaPad_OpenChime", 587.33f, 880.00f, 0.15f);
                _menuCloseChimeClip = SynthesizeTwoToneChime("GorillaPad_CloseChime", 783.99f, 523.25f, 0.14f);
                _saveConfirmChimeClip = SynthesizeThreeToneChime("GorillaPad_SaveChime", 659.25f, 830.61f, 1046.50f, 0.22f);
                _buttonTapFallbackClip = SynthesizeTwoToneChime("GorillaPad_ButtonTap", 1150f, 820f, 0.042f);
                _roomJoinChimeClip = SynthesizeTwoToneChime("GorillaPad_RoomJoinChime", 520f, 780f, 0.18f);
                _creatorAlertChimeClip = SynthesizeThreeToneChime("GorillaPad_CreatorAlertChime", 880f, 1046.50f, 1318.50f, 0.28f);
                _friendRequestChimeClip = SynthesizeFourNoteFriendChime("GorillaPad_FriendRequestChime");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] Audio initialization warning: {ex.Message}");
            }
        }

        private static AudioClip SynthesizeFourNoteFriendChime(string name)
        {
            // Distinct 4-note notification chime ("dı dı dı dın"): 3 crisp short beats + bright sustained 4th beat
            const int sampleRate = 44100;
            float[] noteFreqs = { 659.25f, 783.99f, 880.00f, 1174.66f };
            float[] noteStarts = { 0.000f, 0.095f, 0.190f, 0.285f };
            float[] noteDurations = { 0.085f, 0.085f, 0.085f, 0.215f };
            const float totalDuration = 0.50f;

            int totalSamples = Mathf.RoundToInt(sampleRate * totalDuration);
            float[] samples = new float[totalSamples];

            for (int n = 0; n < 4; n++)
            {
                int startSample = Mathf.RoundToInt(noteStarts[n] * sampleRate);
                int noteSamples = Mathf.RoundToInt(noteDurations[n] * sampleRate);
                float freq = noteFreqs[n];
                float decayTau = n == 3 ? 0.095f : 0.036f;

                for (int j = 0; j < noteSamples; j++)
                {
                    int idx = startSample + j;
                    if (idx >= totalSamples) break;

                    float localT = (float)j / sampleRate;
                    float attack = Mathf.Clamp01(localT / 0.004f);
                    float decay = Mathf.Exp(-localT / decayTau);
                    float tailFade = (j > noteSamples - 180) ? Mathf.Clamp01((noteSamples - j) / 180f) : 1f;
                    float env = attack * decay * tailFade;

                    float wave = Mathf.Sin(2f * Mathf.PI * freq * localT) * 0.80f +
                                 Mathf.Sin(2f * Mathf.PI * (freq * 2f) * localT) * 0.20f;
                    samples[idx] = Mathf.Clamp(samples[idx] + wave * env * 0.48f, -0.95f, 0.95f);
                }
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void PlayFriendRequestChime()
        {
            if (!ConfigManager.SoundEffectsEnabled) return;
            try
            {
                if (_uiAudioSource != null && _friendRequestChimeClip != null)
                {
                    _uiAudioSource.PlayOneShot(_friendRequestChimeClip, 0.85f);
                }
            }
            catch { }
        }

        private static AudioClip SynthesizeTwoToneChime(string name, float freqA, float freqB, float durationSec)
        {
            const int sampleRate = 44100;
            int totalSamples = Mathf.Max(256, Mathf.RoundToInt(sampleRate * durationSec));
            float[] samples = new float[totalSamples];
            int splitSample = totalSamples / 2;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                bool secondNote = i >= splitSample;
                float localT = secondNote ? (float)(i - splitSample) / sampleRate : t;
                float localDur = durationSec * 0.5f;
                float freq = secondNote ? freqB : freqA;

                float attack = Mathf.Clamp01(localT / 0.004f);
                float decay = Mathf.Exp(-localT / Mathf.Max(0.015f, localDur * 0.45f));
                float env = attack * decay;

                float wave = Mathf.Sin(2f * Mathf.PI * freq * localT) * 0.82f +
                             Mathf.Sin(2f * Mathf.PI * (freq * 2f) * localT) * 0.18f;

                samples[i] = wave * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip SynthesizeThreeToneChime(string name, float freqA, float freqB, float freqC, float durationSec)
        {
            const int sampleRate = 44100;
            int totalSamples = Mathf.Max(512, Mathf.RoundToInt(sampleRate * durationSec));
            float[] samples = new float[totalSamples];
            int third = totalSamples / 3;

            for (int i = 0; i < totalSamples; i++)
            {
                int segment = Mathf.Min(2, i / third);
                float localT = (float)(i - segment * third) / sampleRate;
                float localDur = durationSec / 3f;
                float freq = segment == 0 ? freqA : (segment == 1 ? freqB : freqC);

                float attack = Mathf.Clamp01(localT / 0.004f);
                float decay = Mathf.Exp(-localT / Mathf.Max(0.02f, localDur * 0.55f));
                float env = attack * decay;

                float wave = Mathf.Sin(2f * Mathf.PI * freq * localT) * 0.80f +
                             Mathf.Sin(2f * Mathf.PI * (freq * 1.5f) * localT) * 0.20f;

                samples[i] = wave * env * 0.50f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void PlayButtonPressFeedback(bool isVRHandPress)
        {
            bool isLeftHandPressing = AnchoredHand == MenuAnchorHand.Right;

            if (ConfigManager.SoundEffectsEnabled)
            {
                bool playedNativeTap = false;
                try
                {
                    if (GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null)
                    {
                        GorillaTagger.Instance.offlineVRRig.PlayHandTapLocal(67, isLeftHandPressing, 0.12f);
                        playedNativeTap = true;
                    }
                }
                catch { }

                if (!playedNativeTap && _uiAudioSource != null && _buttonTapFallbackClip != null)
                {
                    _uiAudioSource.PlayOneShot(_buttonTapFallbackClip, 0.5f);
                }
            }

            if ((isVRHandPress || CurrentActivationMode == MenuActivationMode.VR) && GorillaTagger.Instance != null)
            {
                try
                {
                    float strength = Mathf.Max(0.15f, GorillaTagger.Instance.tagHapticStrength * 0.42f);
                    GorillaTagger.Instance.StartVibration(isLeftHandPressing, strength, 0.045f);
                }
                catch { }
            }
        }

        public void PlayMenuOpenFeedback()
        {
            try
            {
                if (ConfigManager.SoundEffectsEnabled && _uiAudioSource != null && _menuOpenChimeClip != null)
                {
                    _uiAudioSource.PlayOneShot(_menuOpenChimeClip, 0.60f);
                }

                if (CurrentActivationMode == MenuActivationMode.VR && GorillaTagger.Instance != null)
                {
                    bool isLeftAnchor = AnchoredHand == MenuAnchorHand.Left;
                    GorillaTagger.Instance.StartVibration(isLeftAnchor, GorillaTagger.Instance.tagHapticStrength * 0.35f, 0.05f);
                }
            }
            catch { }
        }

        public void PlayMenuCloseFeedback()
        {
            if (!ConfigManager.SoundEffectsEnabled) return;
            try
            {
                if (_uiAudioSource != null && _menuCloseChimeClip != null)
                {
                    _uiAudioSource.PlayOneShot(_menuCloseChimeClip, 0.55f);
                }
            }
            catch { }
        }

        public void PlaySaveConfirmationFeedback()
        {
            try
            {
                if (ConfigManager.SoundEffectsEnabled && _uiAudioSource != null && _saveConfirmChimeClip != null)
                {
                    _uiAudioSource.PlayOneShot(_saveConfirmChimeClip, 0.80f);
                }

                bool isLeftHandPressing = AnchoredHand == MenuAnchorHand.Right;
                if (GorillaTagger.Instance != null)
                {
                    if (ConfigManager.SoundEffectsEnabled && GorillaTagger.Instance.offlineVRRig != null)
                    {
                        GorillaTagger.Instance.offlineVRRig.PlayHandTapLocal(67, isLeftHandPressing, 0.14f);
                    }
                    GorillaTagger.Instance.StartVibration(isLeftHandPressing, GorillaTagger.Instance.tagHapticStrength * 0.50f, 0.055f);
                }
            }
            catch { }
        }

        // =====================================================================
        // 3. Font System & Runtime Font Switcher (Default Modern + Gorilla Tag Font)
        // =====================================================================
        private Shader _cachedSceneTmpShader;
        private bool _modernFontShaderFixed;
        private bool _gorillaFontAppliedToHierarchy;

        private void BuildFontAssetsAndCacheGorillaFont()
        {
            // First locate Gorilla Tag's native scene TMP_Text / GorillaComputer font and valid TMP SDF shader
            DiscoverGorillaTagNativeFont();

            // 1. Modern Geometric Sans-Serif UI Font: C:\Windows\Fonts\segoeui.ttf (or bahnschrift.ttf / OS Font fallback)
            try
            {
                _osUiFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Bahnschrift", "Roboto", "Arial" }, 48);
                if (_osUiFont != null)
                {
                    DontDestroyOnLoad(_osUiFont);
                }

                string[] uiTtfPaths =
                {
                    @"C:\Windows\Fonts\segoeui.ttf",
                    @"C:\Windows\Fonts\bahnschrift.ttf",
                    @"C:\Windows\Fonts\arial.ttf"
                };

                _modernUiFontAsset = CreateConfiguredTMPFontAsset(uiTtfPaths, _osUiFont, 48, 6);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] Modern UI font creation warning: {ex.Message}");
            }

            // 2. Modern Monospace Footer Font: C:\Windows\Fonts\consola.ttf (or OS Font fallback)
            try
            {
                _osMonoFont = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New", "Cascadia Mono" }, 36);
                if (_osMonoFont != null)
                {
                    DontDestroyOnLoad(_osMonoFont);
                }

                string[] monoTtfPaths =
                {
                    @"C:\Windows\Fonts\consola.ttf",
                    @"C:\Windows\Fonts\cour.ttf"
                };

                _modernMonoFontAsset = CreateConfiguredTMPFontAsset(monoTtfPaths, _osMonoFont, 38, 5);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GorillaPad] Modern Mono font creation warning: {ex.Message}");
            }

            if (_modernUiFontAsset == null)
            {
                _modernUiFontAsset = ResolveFallbackTMPFontAsset();
            }

            if (_modernMonoFontAsset == null)
            {
                _modernMonoFontAsset = _modernUiFontAsset;
            }
        }

        private Shader ResolveValidSceneTMPShader()
        {
            if (_cachedSceneTmpShader != null)
                return _cachedSceneTmpShader;

            try
            {
                if (_gorillaTagFontAsset != null && _gorillaTagFontAsset.material != null && _gorillaTagFontAsset.material.shader != null)
                {
                    _cachedSceneTmpShader = _gorillaTagFontAsset.material.shader;
                    return _cachedSceneTmpShader;
                }
            }
            catch { }

            try
            {
                TMP_Text[] sceneTexts = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (sceneTexts != null)
                {
                    for (int i = 0; i < sceneTexts.Length; i++)
                    {
                        TMP_Text t = sceneTexts[i];
                        if (t == null) continue;
                        if (_canvasObject != null && t.transform.IsChildOf(_canvasObject.transform)) continue;

                        if (t.fontSharedMaterial != null && t.fontSharedMaterial.shader != null)
                        {
                            _cachedSceneTmpShader = t.fontSharedMaterial.shader;
                            return _cachedSceneTmpShader;
                        }

                        if (t.font != null && t.font.material != null && t.font.material.shader != null)
                        {
                            _cachedSceneTmpShader = t.font.material.shader;
                            return _cachedSceneTmpShader;
                        }
                    }
                }
            }
            catch { }

            try
            {
                TMP_FontAsset[] loadedFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                if (loadedFonts != null)
                {
                    for (int i = 0; i < loadedFonts.Length; i++)
                    {
                        TMP_FontAsset fa = loadedFonts[i];
                        if (fa != null && fa != _modernUiFontAsset && fa != _modernMonoFontAsset &&
                            fa.material != null && fa.material.shader != null)
                        {
                            _cachedSceneTmpShader = fa.material.shader;
                            return _cachedSceneTmpShader;
                        }
                    }
                }
            }
            catch { }

            return Shader.Find("TextMeshPro/Mobile/Distance Field") ?? Shader.Find("TextMeshPro/Distance Field");
        }

        private void EnsureFontAssetShaderValid(TMP_FontAsset asset)
        {
            if (asset == null) return;

            Shader validShader = ResolveValidSceneTMPShader();
            if (validShader == null) return;

            try
            {
                if (asset.material == null)
                {
                    Material mat = new Material(validShader);
                    if (asset.atlasTexture != null)
                    {
                        mat.mainTexture = asset.atlasTexture;
                        mat.SetTexture(ShaderUtilities.ID_MainTex, asset.atlasTexture);
                    }
                    DontDestroyOnLoad(mat);
                    asset.material = mat;
                }
                else
                {
                    asset.material.shader = validShader;
                    if (asset.atlasTexture != null)
                    {
                        asset.material.mainTexture = asset.atlasTexture;
                        asset.material.SetTexture(ShaderUtilities.ID_MainTex, asset.atlasTexture);
                    }
                }

                if (asset.atlasTexture != null)
                {
                    asset.material.SetFloat(ShaderUtilities.ID_TextureWidth, asset.atlasTexture.width);
                    asset.material.SetFloat(ShaderUtilities.ID_TextureHeight, asset.atlasTexture.height);
                }
                asset.material.SetFloat(ShaderUtilities.ID_GradientScale, asset.atlasPadding + 1);
                _modernFontShaderFixed = true;
            }
            catch { }
        }

        private void DiscoverGorillaTagNativeFont()
        {
            if (_gorillaTagFontAsset != null) return;
            try
            {
                // 1. Direct lookup on GorillaComputer.instance.monospaceScreenFont
                if (GorillaComputer.instance != null)
                {
                    if (GorillaComputer.instance.monospaceScreenFont != null)
                    {
                        _gorillaTagFontAsset = GorillaComputer.instance.monospaceScreenFont;
                        if (_gorillaTagFontAsset.material != null && _gorillaTagFontAsset.material.shader != null)
                        {
                            _cachedSceneTmpShader = _gorillaTagFontAsset.material.shader;
                        }
                    }
                }

                // 2. Direct lookup on GorillaScoreBoard.boardText.font
                if (_gorillaTagFontAsset == null)
                {
                    GorillaScoreBoard[] scoreBoards = UnityEngine.Object.FindObjectsByType<GorillaScoreBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    if (scoreBoards != null)
                    {
                        for (int i = 0; i < scoreBoards.Length; i++)
                        {
                            GorillaScoreBoard sb = scoreBoards[i];
                            if (sb != null && sb.boardText != null && sb.boardText.font != null)
                            {
                                _gorillaTagFontAsset = sb.boardText.font;
                                if (sb.boardText.fontSharedMaterial != null && sb.boardText.fontSharedMaterial.shader != null)
                                {
                                    _cachedSceneTmpShader = sb.boardText.fontSharedMaterial.shader;
                                }
                                break;
                            }
                        }
                    }
                }

                // 3. Fallback search across loaded TMP_FontAssets for Gorilla Tag's pixel/arcade fonts
                if (_gorillaTagFontAsset == null)
                {
                    TMP_FontAsset[] allTmpFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                    if (allTmpFonts != null)
                    {
                        string[] gorillaKeywords = { "UTA", "Gorilla", "Pixel", "Dogica", "PressStart", "8Bit", "Arcade", "Monke", "Computer", "COC" };
                        for (int k = 0; k < gorillaKeywords.Length && _gorillaTagFontAsset == null; k++)
                        {
                            string kw = gorillaKeywords[k];
                            for (int i = 0; i < allTmpFonts.Length; i++)
                            {
                                TMP_FontAsset candidate = allTmpFonts[i];
                                if (candidate == null || candidate == _modernUiFontAsset || candidate == _modernMonoFontAsset)
                                    continue;

                                if (!string.IsNullOrEmpty(candidate.name) &&
                                    candidate.name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    _gorillaTagFontAsset = candidate;
                                    break;
                                }
                            }
                        }

                        if (_gorillaTagFontAsset == null)
                        {
                            for (int i = 0; i < allTmpFonts.Length; i++)
                            {
                                TMP_FontAsset candidate = allTmpFonts[i];
                                if (candidate != null && candidate != _modernUiFontAsset && candidate != _modernMonoFontAsset)
                                {
                                    _gorillaTagFontAsset = candidate;
                                    break;
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            try
            {
                if (_gorillaTagFontAsset != null && _gorillaTagFontAsset.sourceFontFile != null)
                {
                    _gorillaTagLegacyFont = _gorillaTagFontAsset.sourceFontFile;
                }

                if (_gorillaTagLegacyFont == null)
                {
                    Font[] allLegacyFonts = Resources.FindObjectsOfTypeAll<Font>();
                    if (allLegacyFonts != null)
                    {
                        for (int i = 0; i < allLegacyFonts.Length; i++)
                        {
                            Font f = allLegacyFonts[i];
                            if (f == null || f == _osUiFont || f == _osMonoFont) continue;
                            string n = f.name ?? string.Empty;
                            if (n.IndexOf("UTA", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                n.IndexOf("Pixel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                n.IndexOf("Gorilla", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                n.IndexOf("Dogica", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                _gorillaTagLegacyFont = f;
                                break;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private TMP_FontAsset CreateConfiguredTMPFontAsset(string[] ttfCandidatePaths, Font fallbackOsFont, int samplingSize, int padding)
        {
            TMP_FontAsset asset = null;

            // 1. Try creating TMP_FontAsset directly from C:\Windows\Fonts\*.ttf file path
            if (ttfCandidatePaths != null)
            {
                for (int i = 0; i < ttfCandidatePaths.Length && asset == null; i++)
                {
                    string path = ttfCandidatePaths[i];
                    if (string.IsNullOrEmpty(path) || !File.Exists(path))
                        continue;

                    try
                    {
                        Font ttfFont = new Font(path);
                        DontDestroyOnLoad(ttfFont);
                        asset = TMP_FontAsset.CreateFontAsset(
                            ttfFont,
                            samplingPointSize: samplingSize,
                            atlasPadding: padding,
                            renderMode: GlyphRenderMode.SDFAA,
                            atlasWidth: 1024,
                            atlasHeight: 1024,
                            atlasPopulationMode: AtlasPopulationMode.Dynamic,
                            enableMultiAtlasSupport: true);
                    }
                    catch { }

                    if (asset == null)
                    {
                        try
                        {
                            asset = TMP_FontAsset.CreateFontAsset(path, 0, samplingSize, padding, GlyphRenderMode.SDFAA, 1024, 1024);
                        }
                        catch { }
                    }
                }
            }

            // 2. Fallback to Font.CreateDynamicFontFromOSFont
            if (asset == null && fallbackOsFont != null)
            {
                try
                {
                    asset = TMP_FontAsset.CreateFontAsset(
                        fallbackOsFont,
                        samplingPointSize: samplingSize,
                        atlasPadding: padding,
                        renderMode: GlyphRenderMode.SDFAA,
                        atlasWidth: 1024,
                        atlasHeight: 1024,
                        atlasPopulationMode: AtlasPopulationMode.Dynamic,
                        enableMultiAtlasSupport: true);
                }
                catch { }

                if (asset == null)
                {
                    try
                    {
                        asset = TMP_FontAsset.CreateFontAsset(fallbackOsFont);
                    }
                    catch { }
                }
            }

            if (asset != null)
            {
                DontDestroyOnLoad(asset);
                asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                asset.isMultiAtlasTexturesEnabled = true;

                if (asset.atlasTexture != null)
                {
                    asset.atlasTexture.filterMode = FilterMode.Bilinear;
                }

                // Copy valid TMP SDF shader from an existing Gorilla Tag scene TMP_Text onto asset.material
                EnsureFontAssetShaderValid(asset);

                asset.TryAddCharacters(
                    " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~●←›✓ÇçĞğİıÖöŞşÜü");
            }

            return asset;
        }

        private static TMP_FontAsset ResolveFallbackTMPFontAsset()
        {
            try
            {
                if (TMP_Settings.defaultFontAsset != null)
                {
                    return TMP_Settings.defaultFontAsset;
                }
            }
            catch { }

            try
            {
                TMP_FontAsset[] loadedFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                if (loadedFonts != null && loadedFonts.Length > 0)
                {
                    return loadedFonts[0];
                }
            }
            catch { }

            return null;
        }

        /// <summary>
        /// Applies a subtle dark outline on dark themes, or disables the outline completely on Light themes
        /// so dark typography stays razor-sharp against white/light cards.
        /// </summary>
        private void ApplyThinTextOutline(TMP_Text tmp)
        {
            if (tmp == null) return;

            bool isLight = _activeTheme.IsLightTheme;

            try
            {
                tmp.outlineWidth = isLight ? 0f : 0.14f;
                tmp.outlineColor = isLight ? new Color32(0, 0, 0, 0) : new Color32(0, 0, 0, 217);
            }
            catch { }

            try
            {
                Outline uiOutline = tmp.GetComponent<Outline>();
                if (isLight)
                {
                    if (uiOutline != null)
                    {
                        uiOutline.enabled = false;
                    }
                }
                else
                {
                    if (uiOutline == null)
                    {
                        uiOutline = tmp.gameObject.AddComponent<Outline>();
                    }
                    uiOutline.enabled = true;
                    uiOutline.effectColor = TextOutlineColor;
                    uiOutline.effectDistance = new Vector2(0.85f, -0.85f);
                    uiOutline.useGraphicAlpha = true;
                }
            }
            catch { }
        }

        public void ApplyFontsAcrossAllUIElements()
        {
            if (_canvasObject == null) return;
            if (_gorillaTagFontAsset != null && _gorillaFontAppliedToHierarchy) return;

            DiscoverGorillaTagNativeFont();
            if (_gorillaTagFontAsset != null)
            {
                _gorillaFontAppliedToHierarchy = true;
            }
            if (!_modernFontShaderFixed || _cachedSceneTmpShader == null)
            {
                EnsureFontAssetShaderValid(_modernUiFontAsset);
                EnsureFontAssetShaderValid(_modernMonoFontAsset);
            }

            // Always use Gorilla Tag's native font permanently across the entire menu (fallback to OS font only if scene font isn't loaded yet)
            TMP_FontAsset activePrimaryFont = _gorillaTagFontAsset != null ? _gorillaTagFontAsset : _modernUiFontAsset;
            TMP_FontAsset activeMonoFont = _gorillaTagFontAsset != null
                ? _gorillaTagFontAsset
                : (_modernMonoFontAsset != null ? _modernMonoFontAsset : _modernUiFontAsset);

            TMP_Text[] allTmpTexts = _canvasObject.GetComponentsInChildren<TMP_Text>(true);
            if (allTmpTexts != null)
            {
                for (int i = 0; i < allTmpTexts.Length; i++)
                {
                    TMP_Text tmp = allTmpTexts[i];
                    if (tmp == null) continue;

                    bool isMono = _monospaceTexts.Contains(tmp);
                    TMP_FontAsset targetAsset = isMono ? activeMonoFont : activePrimaryFont;

                    if (targetAsset != null)
                    {
                        tmp.font = targetAsset;
                        if (targetAsset.material != null)
                        {
                            tmp.fontSharedMaterial = targetAsset.material;
                        }
                    }

                    tmp.extraPadding = true;
                    ApplyThinTextOutline(tmp);
                    tmp.SetAllDirty();
                    try
                    {
                        tmp.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: true);
                    }
                    catch { }
                }
            }

            Font legacyTarget = _gorillaTagLegacyFont != null ? _gorillaTagLegacyFont : _osUiFont;

            Text[] allLegacyTexts = _canvasObject.GetComponentsInChildren<Text>(true);
            if (allLegacyTexts != null && legacyTarget != null)
            {
                for (int i = 0; i < allLegacyTexts.Length; i++)
                {
                    Text lt = allLegacyTexts[i];
                    if (lt == null) continue;

                    lt.font = legacyTarget;
                    Outline uiOutline = lt.GetComponent<Outline>();
                    if (_activeTheme.IsLightTheme)
                    {
                        if (uiOutline != null) uiOutline.enabled = false;
                    }
                    else
                    {
                        if (uiOutline == null)
                        {
                            uiOutline = lt.gameObject.AddComponent<Outline>();
                        }
                        uiOutline.enabled = true;
                        uiOutline.effectColor = TextOutlineColor;
                        uiOutline.effectDistance = new Vector2(1f, -1f);
                    }
                }
            }

            // Recalculate marquee widths
            _headerTitleBaseVertices = null;
            _mediaTitleMarquee?.RecalculateBounds(resetTimer: false);
            _mediaAlbumMarquee?.RecalculateBounds(resetTimer: false);
            _mediaArtistMarquee?.RecalculateBounds(resetTimer: false);
        }

        // =====================================================================
        // 4. Settings Actions (Media Control, Theme, Scale, Sound)
        // =====================================================================
        public void ToggleMediaControl()
        {
            ConfigManager.MediaControlEnabled = !ConfigManager.MediaControlEnabled;
            ConfigManager.Save();

            if (ConfigManager.MediaControlEnabled && MediaController.Instance != null)
            {
                MediaController.Instance.ForceRefreshNow();
                SyncMediaWidgetFromController();
            }

            UpdateHeaderMediaButtonVisual();
        }

        private void UpdateHeaderMediaButtonVisual()
        {
            bool enabled = ConfigManager.MediaControlEnabled;
            if (_headerMediaButton != null)
            {
                _headerMediaButton.NormalBgColor = enabled ? _activeTheme.CardHoverBg : _activeTheme.CardBg;
                _headerMediaButton.HoverBgColor = _activeTheme.CardHoverBg;
                _headerMediaButton.PressedBgColor = _activeTheme.CardPressBg;
                _headerMediaButton.NormalBorderColor = enabled ? _activeTheme.CardGlowBorder : _activeTheme.CardBorder;
                _headerMediaButton.HoverBorderColor = _activeTheme.CardGlowBorder;
                _headerMediaButton.ApplyVisualState();
            }

            if (_headerMediaIconImage != null)
            {
                _headerMediaIconImage.color = enabled ? _activeTheme.PrimaryText : _activeTheme.SecondaryText;
            }
        }

        public void ToggleSoundEffects()
        {
            ConfigManager.SoundEffectsEnabled = !ConfigManager.SoundEffectsEnabled;
            ConfigManager.Save();
            RefreshSettingsUIState();
        }

        public void ToggleRgbMenuName()
        {
            ConfigManager.RgbMenuName = !ConfigManager.RgbMenuName;
            ConfigManager.Save();
            RefreshSettingsUIState();
            UpdateRainbowHeaderTitle();
        }

        public void ToggleClockFormat()
        {
            ConfigManager.Clock24Hour = !ConfigManager.Clock24Hour;
            ConfigManager.Save();
            RefreshSettingsUIState();
            UpdateHeaderClock(forceLayoutRebuild: true);
        }

        public void CycleMenuTriggerMode()
        {
            int next = ((int)ConfigManager.MenuTrigger + 1) % 3;
            ConfigManager.MenuTrigger = (MenuTriggerMode)next;
            ConfigManager.Save();

            _leftYPressTimestamps.Clear();
            _rightBPressTimestamps.Clear();
            _leftYHoldTimer = 0f;
            _rightBHoldTimer = 0f;
            _leftYHoldTriggered = false;
            _rightBHoldTriggered = false;

            RefreshSettingsUIState();
        }

        public void SelectPronoun(string pronounOption)
        {
            ConfigManager.SelectedPronouns = ConfigManager.NormalizePronounSelection(pronounOption);
            ConfigManager.Save();
            FriendsManager.SyncLocalCustomProperties(force: true);
            RefreshSettingsUIState();
            RefreshPronounsScreen();

            if (CurrentPage == MenuPage.PlayerChecker)
            {
                RefreshPlayerCheckerScreen();
            }
        }

        // =====================================================================
        // VR Headset Battery Indicator (Conditional: UnityEngine.XR / OpenVR / OVRPlugin)
        // =====================================================================
        private void UpdateHeaderBatteryIndicator(bool forceImmediate = false)
        {
            if (_headerBatteryGroupObj == null) return;

            bool onMainMenu = CurrentPage == MenuPage.MainMenu;
            if (!onMainMenu)
            {
                if (_headerBatteryGroupObj.activeSelf)
                {
                    _headerBatteryGroupObj.SetActive(false);
                }
                return;
            }

            if (forceImmediate)
            {
                _batteryPollTimer = 0f;
            }

            if (IsOpen || forceImmediate)
            {
                _batteryPollTimer -= Time.unscaledDeltaTime;
                if (_batteryPollTimer <= 0f)
                {
                    _batteryPollTimer = 10.0f;
                    _hasValidHeadsetBattery = TryQueryVRHeadsetBattery(out float level);
                    _cachedHeadsetBattery = _hasValidHeadsetBattery ? level : -1f;
                }
            }

            bool show = onMainMenu && _hasValidHeadsetBattery && _cachedHeadsetBattery >= 0.0f && _cachedHeadsetBattery <= 1.0f;
            if (_headerBatteryGroupObj.activeSelf != show)
            {
                _headerBatteryGroupObj.SetActive(show);
            }

            if (!show) return;

            int pct = Mathf.Clamp(Mathf.RoundToInt(_cachedHeadsetBattery * 100f), 0, 100);
            if (_headerBatteryText != null)
            {
                string pctStr = $"%{pct}";
                if (!string.Equals(_headerBatteryText.text, pctStr, StringComparison.Ordinal))
                {
                    _headerBatteryText.text = pctStr;
                }
            }

            if (_headerBatteryFillRect != null)
            {
                const float maxInnerFillWidth = 22f;
                _headerBatteryFillRect.sizeDelta = new Vector2(maxInnerFillWidth * Mathf.Clamp01(_cachedHeadsetBattery), 10f);
            }

            if (_headerBatteryFillImg != null)
            {
                if (pct <= 15)
                    _headerBatteryFillImg.color = new Color(0.92f, 0.38f, 0.40f, 0.96f);
                else if (pct <= 30)
                    _headerBatteryFillImg.color = new Color(0.94f, 0.72f, 0.32f, 0.96f);
                else
                    _headerBatteryFillImg.color = _activeTheme.PrimaryText;
            }
        }

        private bool TryQueryVRHeadsetBattery(out float batteryLevel)
        {
            batteryLevel = -1f;

            // 1. UnityEngine.XR.InputDevices (XRNode.Head, CommonUsages.batteryLevel)
            try
            {
                UnityEngine.XR.InputDevice headDevice = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head);
                if (headDevice.isValid &&
                    headDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.batteryLevel, out float xrBat) &&
                    !float.IsNaN(xrBat) && !float.IsInfinity(xrBat) &&
                    xrBat >= 0.0f && xrBat <= 1.0f)
                {
                    batteryLevel = xrBat;
                    return true;
                }

                _xrHeadDevicesBuffer.Clear();
                UnityEngine.XR.InputDevices.GetDevicesAtXRNode(UnityEngine.XR.XRNode.Head, _xrHeadDevicesBuffer);
                for (int i = 0; i < _xrHeadDevicesBuffer.Count; i++)
                {
                    UnityEngine.XR.InputDevice dev = _xrHeadDevicesBuffer[i];
                    if (dev.isValid &&
                        dev.TryGetFeatureValue(UnityEngine.XR.CommonUsages.batteryLevel, out float devBat) &&
                        !float.IsNaN(devBat) && !float.IsInfinity(devBat) &&
                        devBat >= 0.0f && devBat <= 1.0f)
                    {
                        batteryLevel = devBat;
                        return true;
                    }
                }
            }
            catch { }

            // 2. OpenVR Reflection (Valve.VR.OpenVR.System.GetFloatTrackedDeviceProperty)
            if (TryQueryOpenVrBatteryReflection(out float openVrBat))
            {
                batteryLevel = openVrBat;
                return true;
            }

            // 3. OVRPlugin Reflection (Oculus / Meta Link initialized headset)
            if (TryQueryOvrPluginBatteryReflection(out float ovrBat))
            {
                batteryLevel = ovrBat;
                return true;
            }

            return false;
        }

        private bool TryQueryOpenVrBatteryReflection(out float batteryLevel)
        {
            batteryLevel = -1f;
            try
            {
                if (!_checkedOpenVrBatteryReflection)
                {
                    _checkedOpenVrBatteryReflection = true;
                    Type openVrType = Type.GetType("Valve.VR.OpenVR, Unity.XR.OpenVR", false) ??
                                      Type.GetType("Valve.VR.OpenVR, SteamVR", false);
                    Type cvrSystemType = Type.GetType("Valve.VR.CVRSystem, Unity.XR.OpenVR", false) ??
                                         Type.GetType("Valve.VR.CVRSystem, SteamVR", false);
                    _openVrPropErrorType = Type.GetType("Valve.VR.ETrackedPropertyError, Unity.XR.OpenVR", false) ??
                                            Type.GetType("Valve.VR.ETrackedPropertyError, SteamVR", false);

                    if (openVrType != null && cvrSystemType != null && _openVrPropErrorType != null)
                    {
                        _openVrSystemProp = openVrType.GetProperty("System", BindingFlags.Public | BindingFlags.Static);
                        _openVrGetSystemPropBool = cvrSystemType.GetMethod("GetBoolTrackedDeviceProperty");
                        _openVrGetSystemPropFloat = cvrSystemType.GetMethod("GetFloatTrackedDeviceProperty");
                    }
                }

                if (_openVrSystemProp == null || _openVrGetSystemPropBool == null || _openVrGetSystemPropFloat == null)
                    return false;

                object vrSystem = _openVrSystemProp.GetValue(null, null);
                if (vrSystem == null)
                    return false;

                ParameterInfo[] boolParams = _openVrGetSystemPropBool.GetParameters();
                if (boolParams.Length != 3) return false;

                Type propEnumType = boolParams[1].ParameterType;
                object propProvidesBattery = Enum.ToObject(propEnumType, 1026); // Prop_DeviceProvidesBatteryStatus_Bool
                object propBatteryPct = Enum.ToObject(propEnumType, 1012);      // Prop_DeviceBatteryPercentage_Float
                object errBox = Activator.CreateInstance(_openVrPropErrorType);

                object[] boolArgs = new object[] { 0u, propProvidesBattery, errBox };
                bool providesBattery = (bool)_openVrGetSystemPropBool.Invoke(vrSystem, boolArgs);
                int errCode = Convert.ToInt32(boolArgs[2]);
                if (errCode != 0 || !providesBattery)
                    return false;

                object[] floatArgs = new object[] { 0u, propBatteryPct, Activator.CreateInstance(_openVrPropErrorType) };
                float rawBat = (float)_openVrGetSystemPropFloat.Invoke(vrSystem, floatArgs);
                int floatErr = Convert.ToInt32(floatArgs[2]);

                if (floatErr == 0 && !float.IsNaN(rawBat) && !float.IsInfinity(rawBat) &&
                    rawBat >= 0.0f && rawBat <= 1.0f)
                {
                    batteryLevel = rawBat;
                    return true;
                }
            }
            catch { }

            return false;
        }

        private bool TryQueryOvrPluginBatteryReflection(out float batteryLevel)
        {
            batteryLevel = -1f;
            try
            {
                if (!_checkedOvrBatteryReflection)
                {
                    _checkedOvrBatteryReflection = true;
                    Type ovrType = Type.GetType("OVRPlugin, Oculus.VR", false);
                    if (ovrType != null)
                    {
                        _ovrInitializedProp = ovrType.GetProperty("initialized", BindingFlags.Public | BindingFlags.Static);
                        _ovrHmdPresentProp = ovrType.GetProperty("hmdPresent", BindingFlags.Public | BindingFlags.Static);
                        _ovrBatteryLevelProp = ovrType.GetProperty("batteryLevel", BindingFlags.Public | BindingFlags.Static);
                    }
                }

                if (_ovrInitializedProp == null || _ovrHmdPresentProp == null || _ovrBatteryLevelProp == null)
                    return false;

                bool initialized = (bool)_ovrInitializedProp.GetValue(null, null);
                bool hmdPresent = (bool)_ovrHmdPresentProp.GetValue(null, null);
                if (!initialized || !hmdPresent)
                    return false;

                float val = (float)_ovrBatteryLevelProp.GetValue(null, null);
                if (!float.IsNaN(val) && !float.IsInfinity(val) && val >= 0.0f && val <= 1.0f)
                {
                    batteryLevel = val;
                    return true;
                }
            }
            catch { }

            return false;
        }

        public void ToggleFriendNameColor()
        {
            ConfigManager.FriendNameColorEnabled = !ConfigManager.FriendNameColorEnabled;
            ConfigManager.Save();
            RefreshSettingsUIState();

            if (!ConfigManager.FriendNameColorEnabled)
            {
                VRRigTagManager.Instance?.RestoreAllFriendNametagsImmediate();
            }
            else
            {
                VRRigTagManager.Instance?.MarkMetadataDirty();
            }
        }

        // =====================================================================
        // Rainbow Wave Title, Real-Time Analog + Digital Clock, Lobby Alerts & Beacon
        // =====================================================================
        private void UpdateHeaderClock(bool forceLayoutRebuild = false)
        {
            if (!IsOpen && !forceLayoutRebuild) return;

            DateTime now = DateTime.Now;

            if (_clockDigitalTmp != null)
            {
                bool minuteOrFormatChanged = forceLayoutRebuild ||
                                             _lastClockHour != now.Hour ||
                                             _lastClockMinute != now.Minute ||
                                             _lastClock24H != ConfigManager.Clock24Hour;

                if (minuteOrFormatChanged)
                {
                    _lastClockHour = now.Hour;
                    _lastClockMinute = now.Minute;
                    _lastClock24H = ConfigManager.Clock24Hour;

                    string formattedTime = ConfigManager.Clock24Hour
                        ? now.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)
                        : now.ToString("hh:mm tt", System.Globalization.CultureInfo.InvariantCulture);

                    _lastClockText = formattedTime;
                    _clockDigitalTmp.text = formattedTime;
                    _clockDigitalTmp.ForceMeshUpdate();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(_clockDigitalTmp.rectTransform);
                    if (_clockHeroRect != null)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(_clockHeroRect);
                    }
                }
            }

            if (forceLayoutRebuild || _lastClockSecond != now.Second)
            {
                _lastClockSecond = now.Second;

                if (_clockHourHandRect != null)
                {
                    float hourAngle = ((now.Hour % 12) + now.Minute / 60f) * 30f;
                    _clockHourHandRect.localRotation = Quaternion.Euler(0f, 0f, -hourAngle);
                }

                if (_clockMinuteHandRect != null)
                {
                    float minuteAngle = (now.Minute + now.Second / 60f) * 6f;
                    _clockMinuteHandRect.localRotation = Quaternion.Euler(0f, 0f, -minuteAngle);
                }
            }
        }

        private void UpdateRainbowHeaderTitle()
        {
            if (_headerTitleTmp == null || !IsOpen) return;

            if (!ConfigManager.RgbMenuName)
            {
                if (_wasRgbTitleActiveLastFrame)
                {
                    _wasRgbTitleActiveLastFrame = false;
                    _headerTitleBaseVertices = null;
                    _headerTitleTmp.color = _activeTheme.PrimaryText;
                    _headerTitleTmp.ForceMeshUpdate();
                }
                return;
            }

            if (!_wasRgbTitleActiveLastFrame)
            {
                _wasRgbTitleActiveLastFrame = true;
                _rainbowTitleAnimTimer = 0f;
                CacheHeaderTitleBaseVertices();
            }

            _rainbowTitleAnimTimer -= Time.unscaledDeltaTime;
            if (_rainbowTitleAnimTimer > 0f) return;
            _rainbowTitleAnimTimer = 0.055f; // ~18 Hz throttled rainbow wave

            TMP_TextInfo textInfo = _headerTitleTmp.textInfo;
            if (textInfo == null || textInfo.characterCount == 0 || _headerTitleBaseVertices == null)
            {
                CacheHeaderTitleBaseVertices();
                textInfo = _headerTitleTmp.textInfo;
                if (textInfo == null || textInfo.characterCount == 0 || _headerTitleBaseVertices == null)
                    return;
            }

            float time = Time.unscaledTime;
            float baseHue = time * 0.22f;

            for (int i = 0; i < textInfo.characterCount; i++)
            {
                TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
                if (!charInfo.isVisible) continue;

                int matIndex = charInfo.materialReferenceIndex;
                int vertIndex = charInfo.vertexIndex;
                if (matIndex >= _headerTitleBaseVertices.Length) continue;

                Vector3[] baseVerts = _headerTitleBaseVertices[matIndex];
                Vector3[] vertices = textInfo.meshInfo[matIndex].vertices;
                Color32[] vertexColors = textInfo.meshInfo[matIndex].colors32;
                if (baseVerts == null || vertIndex + 3 >= baseVerts.Length || vertIndex + 3 >= vertices.Length)
                    continue;

                float hue = Mathf.Repeat(baseHue - i * 0.055f, 1f);
                Color32 c = Color.HSVToRGB(hue, 0.78f, 1.00f);
                float waveOffsetY = Mathf.Sin(time * 2.6f - i * 0.45f) * 1.8f;

                for (int v = 0; v < 4; v++)
                {
                    Vector3 baseV = baseVerts[vertIndex + v];
                    vertices[vertIndex + v] = new Vector3(baseV.x, baseV.y + waveOffsetY, baseV.z);
                    vertexColors[vertIndex + v] = c;
                }
            }

            _headerTitleTmp.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }

        private void CacheHeaderTitleBaseVertices()
        {
            if (_headerTitleTmp == null) return;
            _headerTitleTmp.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: true);
            TMP_TextInfo textInfo = _headerTitleTmp.textInfo;
            if (textInfo == null || textInfo.meshInfo == null) return;

            _headerTitleBaseVertices = new Vector3[textInfo.meshInfo.Length][];
            for (int m = 0; m < textInfo.meshInfo.Length; m++)
            {
                Vector3[] src = textInfo.meshInfo[m].vertices;
                if (src != null)
                {
                    Vector3[] copy = new Vector3[src.Length];
                    Array.Copy(src, copy, src.Length);
                    _headerTitleBaseVertices[m] = copy;
                }
            }
        }

        private void UpdateLobbyJoinAndCreatorAlerts()
        {
            if (_creatorAlertDelayTimer > 0f)
            {
                _creatorAlertDelayTimer -= Time.unscaledDeltaTime;
                if (_creatorAlertDelayTimer <= 0f)
                {
                    _creatorAlertDelayTimer = -1f;
                    PlayContentCreatorAlertSound();
                }
            }

            _lobbyAlertPollTimer -= Time.unscaledDeltaTime;
            if (_lobbyAlertPollTimer > 0f) return;
            _lobbyAlertPollTimer = 0.30f;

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
                _wasInPhotonRoom = false;
                _lastAlertedRoomName = string.Empty;
                _alertedCreatorRigIds.Clear();
                return;
            }

            bool justJoinedRoom = !_wasInPhotonRoom || !string.Equals(_lastAlertedRoomName, roomNameNow, StringComparison.Ordinal);
            if (justJoinedRoom)
            {
                _wasInPhotonRoom = true;
                _lastAlertedRoomName = roomNameNow;
                _alertedCreatorRigIds.Clear();
                PlayRoomJoinSound();
            }

            // Scan scene VRRigs for Content Creators (LBANI / LBADE / LBAGS)
            bool detectedNewCreator = false;
            try
            {
                RoomInfoExporter.FillActiveSceneVRRigs(_alertRigsBuffer);
                for (int i = 0; i < _alertRigsBuffer.Count; i++)
                {
                    VRRig rig = _alertRigsBuffer[i];
                    if (rig == null || !rig.gameObject.activeInHierarchy) continue;

                    // Skip local offline rig for creator join alert
                    if (GorillaTagger.Instance != null && rig == GorillaTagger.Instance.offlineVRRig)
                        continue;

                    int rigId = rig.GetInstanceID();
                    if (!_alertedCreatorRigIds.Contains(rigId) && RoomInfoExporter.HasContentCreatorBadge(rig))
                    {
                        _alertedCreatorRigIds.Add(rigId);
                        detectedNewCreator = true;
                    }
                }
            }
            catch { }

            if (detectedNewCreator)
            {
                if (justJoinedRoom)
                {
                    // Brief 0.28s offset so the "dı dın" room join chime finishes cleanly before "dın dın dın"
                    _creatorAlertDelayTimer = 0.28f;
                }
                else
                {
                    PlayContentCreatorAlertSound();
                }
            }
        }

        private void PlayRoomJoinSound()
        {
            if (!ConfigManager.SoundEffectsEnabled) return;
            try
            {
                if (_uiAudioSource != null && _roomJoinChimeClip != null)
                {
                    _uiAudioSource.PlayOneShot(_roomJoinChimeClip, 0.72f);
                }
            }
            catch { }
        }

        private void PlayContentCreatorAlertSound()
        {
            if (!ConfigManager.SoundEffectsEnabled) return;
            try
            {
                if (_uiAudioSource != null && _creatorAlertChimeClip != null)
                {
                    _uiAudioSource.PlayOneShot(_creatorAlertChimeClip, 0.88f);
                }
            }
            catch { }
        }

        private void UpdateTrackedPlayerBeacon()
        {
            if (_trackedPlayerRig == null)
            {
                if (_trackedBeaconObject != null)
                {
                    DestroyTrackedBeacon();
                }
                return;
            }

            // Auto-disable if player left the room, disconnected, or rig became inactive
            if (!PhotonNetwork.InRoom || !_trackedPlayerRig.gameObject.activeInHierarchy)
            {
                ClearPlayerTracking();
                return;
            }

            if (_trackedBeaconObject == null)
            {
                CreateTrackedBeaconObject();
            }

            if (_trackedBeaconObject != null)
            {
                Transform headAnchor = null;
                try
                {
                    if (_trackedPlayerRig.headMesh != null)
                    {
                        headAnchor = _trackedPlayerRig.headMesh.transform;
                    }
                }
                catch { }

                if (headAnchor == null)
                {
                    headAnchor = _trackedPlayerRig.transform;
                }

                Vector3 beaconPos = headAnchor.position + Vector3.up * 0.58f;
                Camera activeCam = Camera.main;
                if (activeCam == null && GorillaTagger.Instance != null && GorillaTagger.Instance.mainCamera != null)
                {
                    activeCam = GorillaTagger.Instance.mainCamera.GetComponent<Camera>();
                }
                float dist = activeCam != null ? Vector3.Distance(activeCam.transform.position, beaconPos) : 0f;
                float distScale = 1f + Mathf.Clamp(dist * 0.025f, 0f, 1.4f);
                float pulse = (0.55f + Mathf.Sin(Time.unscaledTime * 5.0f) * 0.055f) * distScale;
                _trackedBeaconObject.transform.position = beaconPos;
                _trackedBeaconObject.transform.localScale = Vector3.one * pulse;
            }
        }

        private void CreateTrackedBeaconObject()
        {
            _trackedBeaconObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _trackedBeaconObject.name = "GorillaPad_LocateBeacon";
            _trackedBeaconObject.layer = 2;

            Collider col = _trackedBeaconObject.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            _trackedBeaconRenderer = _trackedBeaconObject.GetComponent<Renderer>();
            if (_trackedBeaconRenderer != null)
            {
                // Through-wall ZTest Always overlay shader (GUI/Text Shader renders over world geometry)
                Shader overlayShader = Shader.Find("GUI/Text Shader") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
                if (overlayShader != null)
                {
                    Material mat = new Material(overlayShader);
                    mat.color = new Color(0.16f, 1.00f, 0.44f, 0.92f);
                    mat.renderQueue = 4000;
                    if (mat.HasProperty("_ZTest"))
                    {
                        mat.SetInt("_ZTest", 8); // CompareFunction.Always
                    }
                    _trackedBeaconRenderer.material = mat;
                }
            }
        }

        private void DestroyTrackedBeacon()
        {
            if (_trackedBeaconObject != null)
            {
                Destroy(_trackedBeaconObject);
                _trackedBeaconObject = null;
                _trackedBeaconRenderer = null;
            }
        }

        private void ClearPlayerTracking()
        {
            _trackedPlayerRig = null;
            DestroyTrackedBeacon();
            RefreshLocateTrackButtonLabel();
        }

        private void ToggleLocateTrackCurrentPlayer()
        {
            PlayerCheckerData data = _currentInspectedPlayer ?? RoomInfoExporter.InspectPlayer(PhotonNetwork.LocalPlayer);
            if (data == null || data.Rig == null)
            {
                ClearPlayerTracking();
                return;
            }

            bool isCurrentlyTrackingThisRig = _trackedPlayerRig == data.Rig && _trackedPlayerRig != null;
            if (isCurrentlyTrackingThisRig)
            {
                ClearPlayerTracking();
            }
            else
            {
                _trackedPlayerRig = data.Rig;
                UpdateTrackedPlayerBeacon();
                RefreshLocateTrackButtonLabel();
            }
        }

        private void RefreshLocateTrackButtonLabel()
        {
            if (_locateTrackButtonLabel == null) return;

            bool isTrackingInspected = _trackedPlayerRig != null &&
                                       _currentInspectedPlayer != null &&
                                       _trackedPlayerRig == _currentInspectedPlayer.Rig;

            _locateTrackButtonLabel.text = isTrackingInspected
                ? $"Locate / Track : <color={_activeTheme.SuccessHex}>ON</color>"
                : $"Locate / Track : <color={_activeTheme.SecondaryHex}>OFF</color>";
            _locateTrackButtonLabel.color = _activeTheme.PrimaryText;
        }

        private void OnSavePlayerInfoPressed()
        {
            PlayerCheckerData data = _currentInspectedPlayer ?? RoomInfoExporter.InspectPlayer(PhotonNetwork.LocalPlayer);
            if (RoomInfoExporter.SavePlayerInfoToFile(data, out _))
            {
                PlaySaveConfirmationFeedback();
                if (_savePlayerFeedbackCoroutine != null)
                {
                    StopCoroutine(_savePlayerFeedbackCoroutine);
                }
                _savePlayerFeedbackCoroutine = StartCoroutine(ShowSavedPlayerFeedbackRoutine());
            }
        }

        private IEnumerator ShowSavedPlayerFeedbackRoutine()
        {
            if (_savePlayerInfoButtonLabel != null)
            {
                _savePlayerInfoButtonLabel.text = "Saved!";
                _savePlayerInfoButtonLabel.color = _activeTheme.IsLightTheme
                    ? new Color(0.05f, 0.58f, 0.28f, 1f)
                    : new Color(0.40f, 0.98f, 0.68f, 1f);
            }

            yield return new WaitForSecondsRealtime(1.5f);

            if (_savePlayerInfoButtonLabel != null)
            {
                _savePlayerInfoButtonLabel.text = "Save Player Info";
                _savePlayerInfoButtonLabel.color = _activeTheme.PrimaryText;
            }
            _savePlayerFeedbackCoroutine = null;
        }

        private void OnAddFriendButtonPressed()
        {
            PlayerCheckerData data = _currentInspectedPlayer;
            if (data == null || data.PhotonPlayer == null || data.PhotonPlayer.IsLocal)
                return;

            string uid = data.UserId;
            if (string.IsNullOrWhiteSpace(uid) || uid == "HIDDEN / LOCAL" || uid == "N/A")
                return;

            if (FriendsManager.IsFriend(uid))
                return;

            if (FriendsManager.HasIncomingRequest(uid))
            {
                FriendsManager.AcceptIncomingRequest(uid);
                RefreshAddFriendButtonState(data);
                return;
            }

            if (FriendsManager.HasOutgoingRequest(uid))
                return;

            if (FriendsManager.SendFriendRequest(data.PhotonPlayer))
            {
                RefreshAddFriendButtonState(data);
            }
        }

        private void RefreshAddFriendButtonState(PlayerCheckerData data)
        {
            if (_addFriendButtonLabel == null) return;

            if (data == null || data.PhotonPlayer == null || data.PhotonPlayer.IsLocal ||
                string.IsNullOrWhiteSpace(data.UserId) || data.UserId == "HIDDEN / LOCAL" || data.UserId == "N/A")
            {
                _addFriendButtonLabel.text = "Local Player";
                _addFriendButtonLabel.color = _activeTheme.SecondaryText;
                return;
            }

            string uid = data.UserId.Trim();
            if (FriendsManager.IsFriend(uid))
            {
                _addFriendButtonLabel.text = $"<color={_activeTheme.SuccessHex}>Friends</color>";
                _addFriendButtonLabel.color = _activeTheme.PrimaryText;
            }
            else if (FriendsManager.HasIncomingRequest(uid))
            {
                _addFriendButtonLabel.text = "Accept Friend";
                _addFriendButtonLabel.color = _activeTheme.IsLightTheme
                    ? new Color(0.06f, 0.42f, 0.72f, 1f)
                    : new Color(0.55f, 0.90f, 1.00f, 1f);
            }
            else if (FriendsManager.HasOutgoingRequest(uid))
            {
                _addFriendButtonLabel.text = "Request Sent";
                _addFriendButtonLabel.color = _activeTheme.SecondaryText;
            }
            else if (!FriendsManager.IsGorillaPadUser(data.PhotonPlayer))
            {
                _addFriendButtonLabel.text = "No GorillaPad";
                _addFriendButtonLabel.color = _activeTheme.SecondaryText;
            }
            else
            {
                _addFriendButtonLabel.text = "Add Friend";
                _addFriendButtonLabel.color = _activeTheme.PrimaryText;
            }
        }

        public void ApplyTheme(int themeIndex, bool saveToDisk = true)
        {
            ConfigManager.ThemeIndex = Mathf.Clamp(themeIndex, 0, ThemePresets.Length - 1);
            _activeTheme = ThemePresets[ConfigManager.ThemeIndex];

            RefreshAllThemedVisuals();

            if (saveToDisk)
            {
                ConfigManager.Save();
            }
        }

        private void RefreshAllThemedVisuals()
        {
            if (_mainPanelBgImage != null)
            {
                _mainPanelBgImage.color = _activeTheme.PanelBg;
            }

            if (_mainPanelBorderImage != null) _mainPanelBorderImage.color = _activeTheme.PanelBorder;
            if (_headerDividerImage != null) _headerDividerImage.color = _activeTheme.Divider;

            if (_roomCodePillBgImage != null) _roomCodePillBgImage.color = _activeTheme.CardBg;
            if (_roomCodePillBorderImage != null) _roomCodePillBorderImage.color = _activeTheme.CardBorder;
            if (_settingsScaleCardBgImage != null) _settingsScaleCardBgImage.color = _activeTheme.CardBg;
            if (_settingsScaleCardBorderImage != null) _settingsScaleCardBorderImage.color = _activeTheme.CardBorder;

            for (int i = 0; i < _themedCardsBg.Count; i++)
            {
                if (_themedCardsBg[i] != null) _themedCardsBg[i].color = _activeTheme.CardBg;
            }
            for (int i = 0; i < _themedCardsBorder.Count; i++)
            {
                if (_themedCardsBorder[i] != null) _themedCardsBorder[i].color = _activeTheme.CardBorder;
            }
            for (int i = 0; i < _advValueCardBgs.Count; i++)
            {
                if (_advValueCardBgs[i] != null) _advValueCardBgs[i].color = _activeTheme.CardBg;
            }
            for (int i = 0; i < _advValueCardBorders.Count; i++)
            {
                if (_advValueCardBorders[i] != null) _advValueCardBorders[i].color = _activeTheme.CardBorder;
            }
            for (int i = 0; i < _advTableDividers.Count; i++)
            {
                if (_advTableDividers[i] != null) _advTableDividers[i].color = _activeTheme.Divider;
            }
            if (_roomGameModeSubText != null) _roomGameModeSubText.color = _activeTheme.AccentIcon;

            for (int i = 0; i < _marqueeEdgeFadeImages.Count; i++)
            {
                if (_marqueeEdgeFadeImages[i] != null)
                {
                    _marqueeEdgeFadeImages[i].color = _activeTheme.PanelBg;
                }
            }

            for (int i = 0; i < _primaryThemedTexts.Count; i++)
            {
                TMP_Text t = _primaryThemedTexts[i];
                if (t == null) continue;
                if (t == _headerTitleTmp && ConfigManager.RgbMenuName) continue;
                t.color = _activeTheme.PrimaryText;
            }

            for (int i = 0; i < _secondaryThemedTexts.Count; i++)
            {
                TMP_Text t = _secondaryThemedTexts[i];
                if (t != null) t.color = _activeTheme.SecondaryText;
            }

            for (int i = 0; i < _allMenuTmpTexts.Count; i++)
            {
                ApplyThinTextOutline(_allMenuTmpTexts[i]);
            }

            for (int i = 0; i < _allThemedIcons.Count; i++)
            {
                if (_allThemedIcons[i] != null)
                {
                    _allThemedIcons[i].color = _activeTheme.AccentIcon;
                }
            }

            for (int i = 0; i < _primaryThemedIcons.Count; i++)
            {
                if (_primaryThemedIcons[i] != null)
                {
                    _primaryThemedIcons[i].color = _activeTheme.PrimaryText;
                }
            }

            for (int i = 0; i < _framelessMediaButtons.Count; i++)
            {
                MenuButton fb = _framelessMediaButtons[i];
                if (fb == null) continue;
                fb.NormalIconColor = _activeTheme.IsLightTheme
                    ? new Color(0.24f, 0.30f, 0.38f, 0.92f)
                    : new Color(0.78f, 0.81f, 0.86f, 0.95f);
                fb.HoverIconColor = _activeTheme.PrimaryText;
                fb.ApplyVisualState();
            }

            for (int i = 0; i < _dangerButtons.Count; i++)
            {
                MenuButton db = _dangerButtons[i];
                if (db == null) continue;
                db.NormalBgColor = _activeTheme.DangerBg;
                db.HoverBgColor = _activeTheme.DangerHoverBg;
                db.PressedBgColor = _activeTheme.DangerPressBg;
                db.NormalBorderColor = _activeTheme.DangerBorder;
                db.HoverBorderColor = _activeTheme.DangerHoverBorder;
                db.ApplyVisualState();
            }
            for (int i = 0; i < _dangerTexts.Count; i++)
            {
                if (_dangerTexts[i] != null) _dangerTexts[i].color = _activeTheme.DangerText;
            }
            for (int i = 0; i < _dangerIcons.Count; i++)
            {
                if (_dangerIcons[i] != null) _dangerIcons[i].color = _activeTheme.DangerText;
            }

            for (int i = 0; i < _allThemedButtons.Count; i++)
            {
                MenuButton btn = _allThemedButtons[i];
                if (btn == null || btn.Style == MenuButtonStyle.DangerLeave || btn.Style == MenuButtonStyle.FramelessIcon)
                    continue;

                btn.NormalBgColor = _activeTheme.CardBg;
                btn.HoverBgColor = _activeTheme.CardHoverBg;
                btn.PressedBgColor = _activeTheme.CardPressBg;
                btn.NormalBorderColor = _activeTheme.CardBorder;
                btn.HoverBorderColor = _activeTheme.CardGlowBorder;
                btn.ApplyVisualState();
            }

            UpdateHeaderMediaButtonVisual();
            UpdateHeaderBatteryIndicator(forceImmediate: false);
            RefreshSettingsUIState();
            RefreshMapSettingsUIState();
            RefreshAdvancedSettingsUIState();
            RefreshPronounsScreen();
            if (_currentInspectedPlayer != null || CurrentPage == MenuPage.PlayerChecker)
            {
                RefreshPlayerCheckerScreen();
                RefreshPlayerAdvancedInfoScreen();
            }
            if (CurrentPage == MenuPage.Friends)
            {
                RefreshFriendsScreen();
            }
        }

        public void AdjustMenuScale(float delta)
        {
            float next = Mathf.Round((ConfigManager.MenuScale + delta) * 10f) / 10f;
            ConfigManager.MenuScale = Mathf.Clamp(next, ConfigManager.MinScaleMultiplier, ConfigManager.MaxScaleMultiplier);
            ApplyImmediateScaleTransform();
            RefreshSettingsUIState();
            ConfigManager.Save();
        }

        public void ResetMenuScale()
        {
            ConfigManager.MenuScale = 1.00f;
            ApplyImmediateScaleTransform();
            RefreshSettingsUIState();
            ConfigManager.Save();
        }

        private void ApplyImmediateScaleTransform()
        {
            if (_canvas != null && CurrentActivationMode == MenuActivationMode.VR)
            {
                RectTransform canvasRect = _canvas.GetComponent<RectTransform>();
                if (canvasRect != null)
                {
                    canvasRect.localScale = Vector3.one * (BaseVRWorldScale * ConfigManager.MenuScale);
                }
            }

            if (_panelRect != null && IsOpen)
            {
                float t = Mathf.SmoothStep(0f, 1f, _openAnimProgress);
                float modeMultiplier = CurrentActivationMode == MenuActivationMode.PC ? ConfigManager.MenuScale : 1f;
                float scaleFactor = Mathf.Lerp(ClosedScaleRatio, 1f, t) * modeMultiplier;
                _panelRect.localScale = Vector3.one * scaleFactor;
            }
        }

        // =====================================================================
        // Advanced Settings actions (persisted to GorillaPad/options.txt)
        // =====================================================================
        public void ToggleSmoothPosition()
        {
            ConfigManager.SmoothPosition = !ConfigManager.SmoothPosition;
            ConfigManager.Save();
            RefreshAdvancedSettingsUIState();
        }

        public void ToggleSmoothRotation()
        {
            ConfigManager.SmoothRotation = !ConfigManager.SmoothRotation;
            ConfigManager.Save();
            RefreshAdvancedSettingsUIState();
        }

        private void StepPosOffset(int axis, int dir)
        {
            float step = ConfigManager.PosOffsetStep * dir;
            float lim = ConfigManager.PosOffsetLimit;
            switch (axis)
            {
                case 0: ConfigManager.MenuPosX = Mathf.Clamp(Mathf.Round((ConfigManager.MenuPosX + step) * 100f) / 100f, -lim, lim); break;
                case 1: ConfigManager.MenuPosY = Mathf.Clamp(Mathf.Round((ConfigManager.MenuPosY + step) * 100f) / 100f, -lim, lim); break;
                default: ConfigManager.MenuPosZ = Mathf.Clamp(Mathf.Round((ConfigManager.MenuPosZ + step) * 100f) / 100f, -lim, lim); break;
            }
            ConfigManager.Save();
            RefreshAdvancedSettingsUIState();
        }

        private void StepRotOffset(int axis, int dir)
        {
            int step = ConfigManager.RotOffsetStep * dir;
            int lim = ConfigManager.RotOffsetLimit;
            switch (axis)
            {
                case 0: ConfigManager.MenuRotX = Mathf.Clamp(ConfigManager.MenuRotX + step, -lim, lim); break;
                case 1: ConfigManager.MenuRotY = Mathf.Clamp(ConfigManager.MenuRotY + step, -lim, lim); break;
                default: ConfigManager.MenuRotZ = Mathf.Clamp(ConfigManager.MenuRotZ + step, -lim, lim); break;
            }
            ConfigManager.Save();
            RefreshAdvancedSettingsUIState();
        }

        private void ResetPoseOffsetsAction()
        {
            ConfigManager.ResetPoseOffsets();
            ConfigManager.Save();
            RefreshAdvancedSettingsUIState();
        }

        private void RefreshAdvancedSettingsUIState()
        {
            if (_advSmoothPosLabel != null)
            {
                _advSmoothPosLabel.text = ConfigManager.SmoothPosition
                    ? $"Smooth Position : <color={_activeTheme.PrimaryHex}>ON</color>"
                    : $"Smooth Position : <color={_activeTheme.SecondaryHex}>OFF</color>";
            }

            if (_advSmoothRotLabel != null)
            {
                _advSmoothRotLabel.text = ConfigManager.SmoothRotation
                    ? $"Smooth Rotation : <color={_activeTheme.PrimaryHex}>ON</color>"
                    : $"Smooth Rotation : <color={_activeTheme.SecondaryHex}>OFF</color>";
            }

            float[] pos = { ConfigManager.MenuPosX, ConfigManager.MenuPosY, ConfigManager.MenuPosZ };
            int[] rot = { ConfigManager.MenuRotX, ConfigManager.MenuRotY, ConfigManager.MenuRotZ };
            string[] axes = { "X", "Y", "Z" };
            for (int i = 0; i < 3; i++)
            {
                if (_advPosValueLabels[i] != null)
                {
                    _advPosValueLabels[i].text = $"{axes[i]} {pos[i].ToString("+0.00;-0.00;0.00", System.Globalization.CultureInfo.InvariantCulture)}";
                }
                if (_advRotValueLabels[i] != null)
                {
                    _advRotValueLabels[i].text = $"{axes[i]} {rot[i].ToString("+0;-0;0", System.Globalization.CultureInfo.InvariantCulture)}";
                }
            }
        }

        private void SetActiveSettingsTab(SettingsTab tab)
        {
            MenuButton.NotifyPageOrStateTransition();
            _activeSettingsTab = tab;
            RefreshSettingsUIState();
            if (tab == SettingsTab.Pronouns)
            {
                RefreshPronounsScreen();
            }
        }

        private void RefreshSettingsUIState()
        {
            for (int i = 0; i < _settingsTabRoots.Length; i++)
            {
                bool activeTab = i == (int)_activeSettingsTab;
                if (_settingsTabRoots[i] != null && _settingsTabRoots[i].activeSelf != activeTab)
                {
                    _settingsTabRoots[i].SetActive(activeTab);
                }

                MenuButton tabBtn = _settingsTabButtons[i];
                if (tabBtn != null)
                {
                    tabBtn.NormalBgColor = activeTab ? _activeTheme.CardHoverBg : _activeTheme.CardBg;
                    tabBtn.NormalBorderColor = activeTab ? _activeTheme.CardGlowBorder : _activeTheme.CardBorder;
                    tabBtn.ApplyVisualState();
                    tabBtn.SyncColliderSize();
                }

                if (_settingsTabLabels[i] != null)
                {
                    _settingsTabLabels[i].color = activeTab ? _activeTheme.PrimaryText : _activeTheme.SecondaryText;
                }
            }

            if (_settingsSfxToggleLabel != null)
            {
                _settingsSfxToggleLabel.text = ConfigManager.SoundEffectsEnabled
                    ? $"Sound Effects : <color={_activeTheme.PrimaryHex}>ON</color>"
                    : $"Sound Effects : <color={_activeTheme.SecondaryHex}>OFF</color>";
            }

            if (_settingsClockFormatLabel != null)
            {
                _settingsClockFormatLabel.text = ConfigManager.Clock24Hour
                    ? $"Clock Format : <color={_activeTheme.PrimaryHex}>24H</color>"
                    : $"Clock Format : <color={_activeTheme.PrimaryHex}>12H</color>";
            }

            if (_settingsFriendColorLabel != null)
            {
                _settingsFriendColorLabel.text = ConfigManager.FriendNameColorEnabled
                    ? $"Friend Name Color : <color={_activeTheme.PrimaryHex}>ON</color>"
                    : $"Friend Name Color : <color={_activeTheme.SecondaryHex}>OFF</color>";
            }

            if (_settingsRgbToggleLabel != null)
            {
                _settingsRgbToggleLabel.text = ConfigManager.RgbMenuName
                    ? $"RGB Menu Name : <color={_activeTheme.PrimaryHex}>ON</color>"
                    : $"RGB Menu Name : <color={_activeTheme.SecondaryHex}>OFF</color>";
            }

            if (_settingsMenuTriggerLabel != null)
            {
                _settingsMenuTriggerLabel.text = $"Menu Trigger : <color={_activeTheme.PrimaryHex}>{ConfigManager.GetMenuTriggerLabel()}</color>";
            }

            if (_settingsScaleValueLabel != null)
            {
                _settingsScaleValueLabel.text = $"{ConfigManager.MenuScale:0.0}x";
            }

            int activeIdx = ConfigManager.ThemeIndex;
            for (int i = 0; i < _themeOptionButtons.Length; i++)
            {
                MenuButton btn = _themeOptionButtons[i];
                if (btn == null) continue;

                bool isSelected = i == activeIdx;
                btn.NormalBorderColor = isSelected ? _activeTheme.CardGlowBorder : _activeTheme.CardBorder;
                btn.NormalBgColor = isSelected ? _activeTheme.CardHoverBg : _activeTheme.CardBg;
                btn.ApplyVisualState();

                if (_themeOptionLabels[i] != null && i < ThemePresets.Length)
                {
                    string baseName = ThemePresets[i].Name;
                    _themeOptionLabels[i].text = isSelected ? $"●  {baseName}" : baseName;
                    _themeOptionLabels[i].color = isSelected ? _activeTheme.PrimaryText : _activeTheme.SecondaryText;
                }
            }
        }

        // =====================================================================
        // 5. Dynamic Menu Height Expansion (Media Control ON/OFF)
        // =====================================================================
        private void UpdateDynamicHeightAndMediaFade()
        {
            if (_panelRect == null) return;

            bool mediaEnabled = ConfigManager.MediaControlEnabled;
            bool onMainMenu = CurrentPage == MenuPage.MainMenu;
            bool expandNow = mediaEnabled && onMainMenu;

            float targetHeight = onMainMenu
                ? (expandNow ? ExpandedPanelHeight : CompactMainMenuHeight)
                : SubPagePanelHeight;
            float targetMediaAlpha = expandNow ? 1f : 0f;

            if (Mathf.Approximately(_currentPanelHeight, targetHeight) &&
                Mathf.Approximately(_mediaSectionAlpha, targetMediaAlpha) &&
                Mathf.Approximately(_lastAppliedPanelHeight, targetHeight) &&
                Mathf.Approximately(_lastAppliedMediaAlpha, targetMediaAlpha))
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            float heightLerpT = 1f - Mathf.Exp(-36f * dt);
            float alphaLerpT = 1f - Mathf.Exp(-36f * dt);

            _currentPanelHeight = Mathf.Lerp(_currentPanelHeight, targetHeight, heightLerpT);
            if (Mathf.Abs(_currentPanelHeight - targetHeight) < 0.25f)
            {
                _currentPanelHeight = targetHeight;
            }

            _mediaSectionAlpha = Mathf.Lerp(_mediaSectionAlpha, targetMediaAlpha, alphaLerpT);
            if (Mathf.Abs(_mediaSectionAlpha - targetMediaAlpha) < 0.01f)
            {
                _mediaSectionAlpha = targetMediaAlpha;
            }

            if (!Mathf.Approximately(_lastAppliedPanelHeight, _currentPanelHeight))
            {
                _lastAppliedPanelHeight = _currentPanelHeight;
                _panelRect.sizeDelta = new Vector2(PanelWidth, _currentPanelHeight);

                if (_canvas != null && CurrentActivationMode == MenuActivationMode.VR)
                {
                    RectTransform canvasRect = _canvas.GetComponent<RectTransform>();
                    if (canvasRect != null)
                    {
                        canvasRect.sizeDelta = new Vector2(PanelWidth, _currentPanelHeight);
                    }
                }
            }

            if (_mediaWidgetRoot != null && _mediaWidgetCanvasGroup != null &&
                !Mathf.Approximately(_lastAppliedMediaAlpha, _mediaSectionAlpha))
            {
                _lastAppliedMediaAlpha = _mediaSectionAlpha;
                bool shouldBeActive = _mediaSectionAlpha > 0.01f;
                if (_mediaWidgetRoot.activeSelf != shouldBeActive)
                {
                    _mediaWidgetRoot.SetActive(shouldBeActive);
                }
                _mediaWidgetCanvasGroup.alpha = _mediaSectionAlpha;
                _mediaWidgetCanvasGroup.interactable = expandNow;
                _mediaWidgetCanvasGroup.blocksRaycasts = expandNow;
            }
        }

        private void SyncMediaWidgetFromController()
        {
            MediaController mc = MediaController.Instance;
            if (mc == null) return;

            _mediaTitleMarquee?.SetText(mc.CurrentTitle);
            _mediaAlbumMarquee?.SetText(mc.CurrentAlbum);
            _mediaArtistMarquee?.SetText(mc.CurrentArtist);

            if (_mediaAlbumCoverImage != null && mc.CurrentCoverSprite != null)
            {
                _mediaAlbumCoverImage.sprite = mc.CurrentCoverSprite;
            }

            if (_mediaPlayPauseIconImage != null)
            {
                MenuIconType playIcon = mc.IsPlaying ? MenuIconType.MediaPause : MenuIconType.MediaPlay;
                if (_iconSprites.TryGetValue(playIcon, out Sprite sp))
                {
                    _mediaPlayPauseIconImage.sprite = sp;
                }
            }
        }

        // =====================================================================
        // 6. Dual-Mode Activation (VR 3x Tap / 2x Tap / Hold 1s & PC 'L' Key)
        // =====================================================================
        private void PollVRAndPCActivationInputs()
        {
            if (PlayerCheckerSelector.Instance != null && PlayerCheckerSelector.Instance.IsSelecting)
            {
                return;
            }

            float now = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            bool leftYNow = false;
            bool rightBNow = false;

            try
            {
                if (ControllerInputPoller.instance != null)
                {
                    leftYNow = ControllerInputPoller.instance.leftControllerSecondaryButton;
                    rightBNow = ControllerInputPoller.instance.rightControllerSecondaryButton;
                }
            }
            catch { }

            MenuTriggerMode triggerMode = ConfigManager.MenuTrigger;

            if (triggerMode == MenuTriggerMode.Hold1s)
            {
                if (leftYNow)
                {
                    if (!_leftYHoldTriggered)
                    {
                        _leftYHoldTimer += dt;
                        if (_leftYHoldTimer >= HoldActivationSeconds)
                        {
                            _leftYHoldTriggered = true;
                            ToggleMenuVR(MenuAnchorHand.Left);
                        }
                    }
                }
                else
                {
                    _leftYHoldTimer = 0f;
                    _leftYHoldTriggered = false;
                }

                if (rightBNow)
                {
                    if (!_rightBHoldTriggered)
                    {
                        _rightBHoldTimer += dt;
                        if (_rightBHoldTimer >= HoldActivationSeconds)
                        {
                            _rightBHoldTriggered = true;
                            ToggleMenuVR(MenuAnchorHand.Right);
                        }
                    }
                }
                else
                {
                    _rightBHoldTimer = 0f;
                    _rightBHoldTriggered = false;
                }
            }
            else
            {
                int requiredCount = triggerMode == MenuTriggerMode.DoubleTap ? 2 : 3;

                if (leftYNow && !_wasLeftYHeld)
                {
                    if (RegisterButtonPressAndCheckCount(_leftYPressTimestamps, now, requiredCount))
                    {
                        ToggleMenuVR(MenuAnchorHand.Left);
                    }
                }

                if (rightBNow && !_wasRightBHeld)
                {
                    if (RegisterButtonPressAndCheckCount(_rightBPressTimestamps, now, requiredCount))
                    {
                        ToggleMenuVR(MenuAnchorHand.Right);
                    }
                }
            }

            _wasLeftYHeld = leftYNow;
            _wasRightBHeld = rightBNow;

            if (WasPCMenuToggleKeyPressedThisFrame())
            {
                ToggleMenuPC();
            }
        }

        private static bool RegisterButtonPressAndCheckCount(List<float> timestamps, float now, int requiredCount)
        {
            for (int i = timestamps.Count - 1; i >= 0; i--)
            {
                if ((now - timestamps[i]) > MultiTapWindowSeconds)
                {
                    timestamps.RemoveAt(i);
                }
            }

            timestamps.Add(now);
            if (timestamps.Count >= requiredCount)
            {
                timestamps.Clear();
                return true;
            }

            return false;
        }

        private static bool WasPCMenuToggleKeyPressedThisFrame()
        {
            try
            {
                if (Keyboard.current != null)
                {
                    return Keyboard.current.lKey.wasPressedThisFrame;
                }
            }
            catch { }

            try
            {
                return Input.GetKeyDown(KeyCode.L);
            }
            catch
            {
                return false;
            }
        }

        public void ToggleMenuVR(MenuAnchorHand triggeringHand)
        {
            MenuButton.NotifyPageOrStateTransition();

            if (IsOpen && CurrentActivationMode == MenuActivationMode.VR && AnchoredHand == triggeringHand)
            {
                CloseMenu();
                return;
            }

            AnchoredHand = triggeringHand;
            _snapVRPoseNextFrame = true;
            OpenMenu(MenuActivationMode.VR);
        }

        public void ToggleMenuPC()
        {
            MenuButton.NotifyPageOrStateTransition();

            if (IsOpen && CurrentActivationMode == MenuActivationMode.PC)
            {
                CloseMenu();
            }
            else
            {
                OpenMenu(MenuActivationMode.PC);
            }
        }

        public void OpenMenu(MenuActivationMode mode)
        {
            bool wasAlreadyOpen = IsOpen;
            CurrentActivationMode = mode;
            MenuButton.NotifyPageOrStateTransition();

            if (mode == MenuActivationMode.VR && !wasAlreadyOpen)
            {
                _snapVRPoseNextFrame = true;
            }

            if (_canvasObject != null && !_canvasObject.activeSelf)
            {
                _canvasObject.SetActive(true);
            }

            ConfigureCanvasForMode(mode);
            ApplyFontsAcrossAllUIElements();
            EnforceNonSolidMenuPhysics();

            if (ConfigManager.MediaControlEnabled && MediaController.Instance != null)
            {
                MediaController.Instance.ForceRefreshNow();
                SyncMediaWidgetFromController();
            }

            if (mode == MenuActivationMode.PC)
            {
                if (!_cursorOverriddenByMenu)
                {
                    _savedCursorLockMode = Cursor.lockState;
                    _savedCursorVisible = Cursor.visible;
                    _cursorOverriddenByMenu = true;
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                RestoreCursorIfOverridden();
            }

            IsOpen = true;
            _footerRefreshTimer = 0f;
            RoomInfoExporter.EnsureLocalCreationDateFetched();
            UpdateHeaderClock(forceLayoutRebuild: true);
            UpdateHeaderBatteryIndicator(forceImmediate: true);
            RefreshMainMenuFriendsBadge();

            if (!wasAlreadyOpen)
            {
                PlayMenuOpenFeedback();
            }

            if (CurrentPage == MenuPage.RoomInfo)
            {
                RefreshRoomInfoScreen();
            }
            else if (CurrentPage == MenuPage.MapSettings)
            {
                RefreshMapSettingsUIState();
            }
            else if (CurrentPage == MenuPage.PlayerChecker)
            {
                RefreshPlayerCheckerScreen();
            }
            else if (CurrentPage == MenuPage.Settings)
            {
                RefreshSettingsUIState();
            }
            else if (CurrentPage == MenuPage.Friends)
            {
                RefreshFriendsScreen();
            }
            else if (CurrentPage == MenuPage.Pronouns)
            {
                RefreshPronounsScreen();
            }
        }

        public void CloseMenu()
        {
            bool wasOpen = IsOpen;
            MenuButton.NotifyPageOrStateTransition();
            IsOpen = false;
            RestoreCursorIfOverridden();

            if (wasOpen)
            {
                PlayMenuCloseFeedback();
            }
        }

        private void RestoreCursorIfOverridden()
        {
            if (!_cursorOverriddenByMenu) return;
            _cursorOverriddenByMenu = false;

            Cursor.lockState = _savedCursorLockMode;
            Cursor.visible = _savedCursorVisible;
        }

        // =====================================================================
        // 7. Canvas Attachment, Open/Close Scale-and-Fade (0.92 -> 1.0 over 0.20s)
        //    & Exponential VR Hand-Tracking Smoothing (followSpeed = 22f)
        // =====================================================================
        private void ConfigureCanvasForMode(MenuActivationMode mode)
        {
            if (_canvas == null || _panelRect == null) return;

            if (mode == MenuActivationMode.PC)
            {
                _canvas.transform.SetParent(transform, false);
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 1000;

                if (_canvasScaler != null)
                {
                    _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    _canvasScaler.referenceResolution = new Vector2(1600f, 920f);
                    _canvasScaler.matchWidthOrHeight = 0.5f;
                }

                _panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                _panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                _panelRect.pivot = new Vector2(0.5f, 0.5f);
                _panelRect.anchoredPosition = Vector2.zero;
                _panelRect.localRotation = Quaternion.identity;
            }
            else
            {
                _canvas.transform.SetParent(transform, true);

                if (_canvasScaler != null)
                {
                    _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                    _canvasScaler.scaleFactor = 1f;
                }

                _canvas.renderMode = RenderMode.WorldSpace;
                _canvas.worldCamera = Camera.main;

                RectTransform canvasRect = _canvas.GetComponent<RectTransform>();
                if (canvasRect != null)
                {
                    canvasRect.sizeDelta = new Vector2(PanelWidth, _currentPanelHeight);
                    canvasRect.localScale = Vector3.one * (BaseVRWorldScale * ConfigManager.MenuScale);
                }

                _panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                _panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                _panelRect.pivot = new Vector2(0.5f, 0.5f);
                _panelRect.anchoredPosition = Vector2.zero;
                _panelRect.localRotation = Quaternion.identity;

                UpdateVRHandAttachmentTransform(forceInstantSnap: true);
            }
        }

        private void UpdateMenuScaleAndAttachment()
        {
            if (_panelRect == null || _canvasObject == null) return;

            float target = IsOpen ? 1f : 0f;
            if (!Mathf.Approximately(_openAnimProgress, target))
            {
                float step = Time.unscaledDeltaTime / OpenCloseDurationSeconds;
                _openAnimProgress = Mathf.MoveTowards(_openAnimProgress, target, step);

                // Smoothstep curve for 0.20s scale (0.92f -> targetScale) and alpha (0 -> 1)
                float eased = Mathf.SmoothStep(0f, 1f, _openAnimProgress);
                float modeMultiplier = CurrentActivationMode == MenuActivationMode.PC ? ConfigManager.MenuScale : 1f;
                float scaleRatio = Mathf.Lerp(ClosedScaleRatio, 1f, eased);
                _panelRect.localScale = Vector3.one * (scaleRatio * modeMultiplier);

                if (_mainPanelCanvasGroup != null)
                {
                    _mainPanelCanvasGroup.alpha = eased;
                }

                if (!IsOpen && _openAnimProgress <= 0.001f)
                {
                    _panelRect.localScale = Vector3.zero;
                    if (_mainPanelCanvasGroup != null) _mainPanelCanvasGroup.alpha = 0f;
                    _canvasObject.SetActive(false);
                }
            }

        }

        private void LateUpdate()
        {
            // Pose is solved after Gorilla Tag's hand followers / locomotion have updated this frame.
            if (_canvasObject != null && _canvasObject.activeSelf && CurrentActivationMode == MenuActivationMode.VR)
            {
                UpdateVRHandAttachmentTransform(forceInstantSnap: _snapVRPoseNextFrame);
                _snapVRPoseNextFrame = false;
            }
            else
            {
                _hasLastBodyPos = false;
            }
        }

        private static Vector3 GetBodyWorldPosition()
        {
            GorillaLocomotion.GTPlayer p = GorillaLocomotion.GTPlayer.Instance;
            return p != null ? p.transform.position : Vector3.zero;
        }

        /// <summary>
        /// Anchors the menu strictly centered above the top surface of the wrist / lower forearm:
        /// - 0f sideways offset
        /// - ~0.095f elevated upward along the dorsal/top wrist normal
        /// - ~0.105f shifted back from the palm/fingers toward the wrist along the forearm axis
        /// Locks position tightly in local wrist space to prevent arm-swing clipping while keeping smooth rotational stabilization.
        /// </summary>
        private void UpdateVRHandAttachmentTransform(bool forceInstantSnap = false)
        {
            Transform handTransform = GetHandTransform(AnchoredHand);
            if (handTransform == null || _canvas == null) return;

            // Left = +1, Right = -1: mirrors local X position and Y/Z rotation so both wrists look identical.
            float mirror = AnchoredHand == MenuAnchorHand.Left ? 1f : -1f;

            // Frame-to-frame body movement (walking / jumping / turning) is applied to the smoothed pose
            // BEFORE smoothing toward the wrist target, so locomotion never causes lag or arm clipping.
            Vector3 bodyPos = GetBodyWorldPosition();
            Vector3 bodyDelta = _hasLastBodyPos ? bodyPos - _lastBodyPos : Vector3.zero;
            _lastBodyPos = bodyPos;
            _hasLastBodyPos = true;

            // Compute dynamic bottom-edge clearance so even when expanded, the wristwatch hologram floats cleanly
            // above the dorsal/top surface of the wrist with zero arm/hand clipping from any viewing angle.
            float currentWorldScale = BaseVRWorldScale * ConfigManager.MenuScale;
            float halfMenuHeightMeters = (_currentPanelHeight * 0.5f) * currentWorldScale;

            Vector3 dorsalUp = (handTransform.up * 0.74f + Vector3.up * 0.26f).normalized;
            Vector3 forearmBack = -handTransform.forward;
            Vector3 wristCenterPos = handTransform.position
                + dorsalUp * (halfMenuHeightMeters + 0.125f)
                + forearmBack * 0.125f;

            // Add mirrored fine-tune user offsets from Advanced Settings
            Vector3 userOffsetWorld =
                handTransform.right * (mirror * ConfigManager.MenuPosX) +
                dorsalUp * ConfigManager.MenuPosY +
                handTransform.forward * ConfigManager.MenuPosZ;

            Vector3 targetPos = wristCenterPos + userOffsetWorld;

            // Clip guard: never let the menu centre sit closer to the wrist/hand than minimum dorsal clearance
            Vector3 handPos = handTransform.position;
            Vector3 away = targetPos - handPos;
            float minClearance = Mathf.Max(WristMinClearanceMeters, halfMenuHeightMeters + 0.110f);
            if (away.sqrMagnitude < minClearance * minClearance)
            {
                Vector3 dir = away.sqrMagnitude > 1e-6f ? away.normalized : dorsalUp;
                targetPos = handPos + dir * minClearance;
            }

            Quaternion baseRot;
            Camera cam = Camera.main;
            if (cam == null && GorillaTagger.Instance != null && GorillaTagger.Instance.mainCamera != null)
            {
                cam = GorillaTagger.Instance.mainCamera.GetComponent<Camera>();
            }

            Vector3 lookDir = cam != null ? targetPos - cam.transform.position : Vector3.zero;
            if (lookDir.sqrMagnitude > 0.0001f)
            {
                Vector3 upRef = Vector3.Lerp(Vector3.up, dorsalUp, 0.34f).normalized;
                baseRot = Quaternion.LookRotation(lookDir.normalized, upRef);
            }
            else
            {
                baseRot = handTransform.rotation * Quaternion.Euler(22f, 90f * mirror, 0f);
            }

            Quaternion targetRot = baseRot * Quaternion.Euler(
                ConfigManager.MenuRotX,
                mirror * ConfigManager.MenuRotY,
                mirror * ConfigManager.MenuRotZ);

            if (forceInstantSnap)
            {
                _canvas.transform.position = targetPos;
                _canvas.transform.rotation = targetRot;
                return;
            }

            float dt = Time.deltaTime > 0.0001f ? Time.deltaTime : Time.unscaledDeltaTime;
            Vector3 currentPos = _canvas.transform.position + bodyDelta;

            if (ConfigManager.SmoothPosition)
            {
                float posT = 1f - Mathf.Exp(-PosSmoothSpeed * dt);
                _canvas.transform.position = Vector3.Lerp(currentPos, targetPos, posT);
            }
            else
            {
                _canvas.transform.position = targetPos;
            }

            if (ConfigManager.SmoothRotation)
            {
                float rotSmoothSpeed = Mathf.Max(8f, ConfigManager.HandFollowSpeed);
                float rotT = 1f - Mathf.Exp(-rotSmoothSpeed * dt);
                _canvas.transform.rotation = Quaternion.Slerp(_canvas.transform.rotation, targetRot, rotT);
            }
            else
            {
                _canvas.transform.rotation = targetRot;
            }
        }

        private static Transform GetHandTransform(MenuAnchorHand hand)
        {
            bool isLeft = hand == MenuAnchorHand.Left;

            if (GorillaLocomotion.GTPlayer.Instance != null)
            {
                try
                {
                    Transform follower = GorillaLocomotion.GTPlayer.Instance.GetHandFollower(isLeft);
                    if (follower != null)
                        return follower;
                }
                catch { }
            }

            if (GorillaTagger.Instance != null)
            {
                if (isLeft && GorillaTagger.Instance.leftHandTransform != null)
                    return GorillaTagger.Instance.leftHandTransform;

                if (!isLeft && GorillaTagger.Instance.rightHandTransform != null)
                    return GorillaTagger.Instance.rightHandTransform;
            }

            if (GorillaLocomotion.GTPlayer.Instance != null)
            {
                Transform ctrl = GorillaLocomotion.GTPlayer.Instance.GetControllerTransform(isLeft);
                if (ctrl != null)
                    return ctrl;
            }

            return null;
        }

        public Transform GetOppositeHandFingertipTransform()
        {
            if (AnchoredHand == MenuAnchorHand.Left)
            {
                if (_rightIndexFingertipCollider != null) return _rightIndexFingertipCollider.transform;
                if (GorillaTagger.Instance != null && GorillaTagger.Instance.rightHandTriggerCollider != null)
                    return GorillaTagger.Instance.rightHandTriggerCollider.transform;
            }
            else
            {
                if (_leftIndexFingertipCollider != null) return _leftIndexFingertipCollider.transform;
                if (GorillaTagger.Instance != null && GorillaTagger.Instance.leftHandTriggerCollider != null)
                    return GorillaTagger.Instance.leftHandTriggerCollider.transform;
            }
            return null;
        }

        // =====================================================================
        // 8. 1:1 Opposite-Hand Index Fingertip Trigger Hitbox & Non-Solid Physics Enforcement
        // =====================================================================
        private void EnsureVRFingerTriggerColliders()
        {
            if (GorillaTagger.Instance == null) return;

            if (_leftIndexFingertipCollider == null && GorillaTagger.Instance.leftHandTriggerCollider != null)
            {
                _leftIndexFingertipCollider = CreateOrGetExactFingertipSphereCollider(
                    GorillaTagger.Instance.leftHandTriggerCollider.transform,
                    "GorillaPad_LeftFingertipTrigger");
                IgnoreMenuColliderAgainstPlayerPhysics(_leftIndexFingertipCollider);
            }

            if (_rightIndexFingertipCollider == null && GorillaTagger.Instance.rightHandTriggerCollider != null)
            {
                _rightIndexFingertipCollider = CreateOrGetExactFingertipSphereCollider(
                    GorillaTagger.Instance.rightHandTriggerCollider.transform,
                    "GorillaPad_RightFingertipTrigger");
                IgnoreMenuColliderAgainstPlayerPhysics(_rightIndexFingertipCollider);
            }

            // Only keep the opposite hand's fingertip trigger collider active when the VR menu is open
            bool vrMenuOpen = IsOpen && CurrentActivationMode == MenuActivationMode.VR;
            if (_leftIndexFingertipCollider != null)
            {
                _leftIndexFingertipCollider.isTrigger = true;
                _leftIndexFingertipCollider.enabled = vrMenuOpen && AnchoredHand == MenuAnchorHand.Right;
            }
            if (_rightIndexFingertipCollider != null)
            {
                _rightIndexFingertipCollider.isTrigger = true;
                _rightIndexFingertipCollider.enabled = vrMenuOpen && AnchoredHand == MenuAnchorHand.Left;
            }
        }

        private static SphereCollider CreateOrGetExactFingertipSphereCollider(Transform fingertipTransform, string name)
        {
            if (fingertipTransform == null) return null;

            Transform existing = fingertipTransform.Find(name);
            if (existing != null)
            {
                existing.gameObject.layer = 2;
                existing.localPosition = Vector3.zero;
                SphereCollider existingSc = existing.GetComponent<SphereCollider>();
                if (existingSc != null) existingSc.isTrigger = true;
                return existingSc;
            }

            GameObject fingerObj = new GameObject(name);
            fingerObj.layer = 2; // Layer 2: Ignore Raycast
            fingerObj.transform.SetParent(fingertipTransform, false);
            fingerObj.transform.localPosition = Vector3.zero;
            fingerObj.transform.localRotation = Quaternion.identity;

            SphereCollider sc = fingerObj.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.015f;

            Rigidbody rb = fingerObj.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            return sc;
        }

        /// <summary>
        /// Fix 2: Eliminates the "Air-Platform / Flying Upward" physics bug by forcing collider.isTrigger = true
        /// on every collider in the menu hierarchy, assigning Layer 2 (Ignore Raycast) to all menu GameObjects,
        /// and calling Physics.IgnoreCollision against GTPlayer's bodyCollider, headCollider, and hand followers.
        /// </summary>
        public void EnforceNonSolidMenuPhysics()
        {
            try
            {
                gameObject.layer = 2;
                if (_canvasObject == null) return;

                Transform[] allTransforms = _canvasObject.GetComponentsInChildren<Transform>(true);
                if (allTransforms != null)
                {
                    for (int i = 0; i < allTransforms.Length; i++)
                    {
                        if (allTransforms[i] != null)
                        {
                            allTransforms[i].gameObject.layer = 2;
                        }
                    }
                }

                Collider[] menuColliders = _canvasObject.GetComponentsInChildren<Collider>(true);
                if (menuColliders != null)
                {
                    for (int i = 0; i < menuColliders.Length; i++)
                    {
                        Collider c = menuColliders[i];
                        if (c == null) continue;
                        c.isTrigger = true;
                        IgnoreMenuColliderAgainstPlayerPhysics(c);
                    }
                }

                if (_leftIndexFingertipCollider != null)
                {
                    _leftIndexFingertipCollider.isTrigger = true;
                    IgnoreMenuColliderAgainstPlayerPhysics(_leftIndexFingertipCollider);
                }

                if (_rightIndexFingertipCollider != null)
                {
                    _rightIndexFingertipCollider.isTrigger = true;
                    IgnoreMenuColliderAgainstPlayerPhysics(_rightIndexFingertipCollider);
                }
            }
            catch { }
        }

        public void IgnoreMenuColliderAgainstPlayerPhysics(Collider menuCol)
        {
            if (menuCol == null) return;
            menuCol.isTrigger = true;

            try
            {
                GorillaLocomotion.GTPlayer player = GorillaLocomotion.GTPlayer.Instance;
                if (player != null)
                {
                    if (player.bodyCollider != null)
                        Physics.IgnoreCollision(menuCol, player.bodyCollider, true);

                    if (player.headCollider != null)
                        Physics.IgnoreCollision(menuCol, player.headCollider, true);

                    Collider[] playerCols = player.GetComponentsInChildren<Collider>(true);
                    if (playerCols != null)
                    {
                        for (int i = 0; i < playerCols.Length; i++)
                        {
                            Collider pc = playerCols[i];
                            if (pc != null && pc != menuCol && !pc.isTrigger)
                            {
                                Physics.IgnoreCollision(menuCol, pc, true);
                            }
                        }
                    }
                }

                if (GorillaTagger.Instance != null)
                {
                    Collider[] taggerCols = GorillaTagger.Instance.GetComponentsInChildren<Collider>(true);
                    if (taggerCols != null)
                    {
                        for (int i = 0; i < taggerCols.Length; i++)
                        {
                            Collider tc = taggerCols[i];
                            if (tc != null && tc != menuCol && !tc.isTrigger)
                            {
                                Physics.IgnoreCollision(menuCol, tc, true);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void UpdateOppositeHandVelocityTracking()
        {
            Transform fingertip = GetOppositeHandFingertipTransform();
            if (fingertip == null)
            {
                _hasLastOppositeFingertipPos = false;
                _smoothedOppositeHandSpeed = 0f;
                return;
            }

            float dt = Time.unscaledDeltaTime;
            Vector3 currentPos = fingertip.position;
            float measuredSpeed = 0f;

            // Check GorillaTriggerColliderHandIndicator velocity first if available
            try
            {
                GameObject triggerObj = AnchoredHand == MenuAnchorHand.Left
                    ? GorillaTagger.Instance?.rightHandTriggerCollider
                    : GorillaTagger.Instance?.leftHandTriggerCollider;

                if (triggerObj != null)
                {
                    GorillaTriggerColliderHandIndicator ind = triggerObj.GetComponent<GorillaTriggerColliderHandIndicator>();
                    if (ind != null)
                    {
                        measuredSpeed = ind.currentVelocity.magnitude;
                    }
                }
            }
            catch { }

            if (_hasLastOppositeFingertipPos && dt > 0.0001f)
            {
                float frameSpeed = Vector3.Distance(currentPos, _lastOppositeFingertipPos) / dt;
                measuredSpeed = Mathf.Max(measuredSpeed, frameSpeed);
            }

            _lastOppositeFingertipPos = currentPos;
            _hasLastOppositeFingertipPos = true;
            _smoothedOppositeHandSpeed = Mathf.Lerp(_smoothedOppositeHandSpeed, measuredSpeed, 1f - Mathf.Exp(-20f * Mathf.Max(0.001f, dt)));
        }

        public float GetOppositeHandSpeedMetersPerSec()
        {
            return _smoothedOppositeHandSpeed;
        }

        public bool IsValidOppositeHandFingerCollider(Collider col)
        {
            if (col == null) return false;

            bool requireLeftHandPress = AnchoredHand == MenuAnchorHand.Right;

            GorillaTriggerColliderHandIndicator indicator = col.GetComponentInParent<GorillaTriggerColliderHandIndicator>();
            if (indicator != null)
            {
                return indicator.isLeftHand == requireLeftHandPress;
            }

            if (!requireLeftHandPress)
            {
                if (_rightIndexFingertipCollider != null && col == _rightIndexFingertipCollider)
                    return true;

                if (GorillaTagger.Instance != null &&
                    GorillaTagger.Instance.rightHandTriggerCollider != null &&
                    (col == GorillaTagger.Instance.rightHandTriggerCollider ||
                     col.transform.IsChildOf(GorillaTagger.Instance.rightHandTriggerCollider.transform)))
                {
                    return true;
                }
            }
            else
            {
                if (_leftIndexFingertipCollider != null && col == _leftIndexFingertipCollider)
                    return true;

                if (GorillaTagger.Instance != null &&
                    GorillaTagger.Instance.leftHandTriggerCollider != null &&
                    (col == GorillaTagger.Instance.leftHandTriggerCollider ||
                     col.transform.IsChildOf(GorillaTagger.Instance.leftHandTriggerCollider.transform)))
                {
                    return true;
                }
            }

            return false;
        }

        // =====================================================================
        // 9. Animated Screen Transitions (0.16s Cross-Fade + 10px Horizontal Slide)
        // =====================================================================
        public void SwitchToPage(MenuPage targetPage)
        {
            SwitchToPageAnimated(targetPage, animate: isActiveAndEnabled && _canvasObject != null && _canvasObject.activeInHierarchy);
        }

        private void SwitchToPageAnimated(MenuPage targetPage, bool animate)
        {
            MenuButton.NotifyPageOrStateTransition();
            if (targetPage == MenuPage.Pronouns)
            {
                _activeSettingsTab = SettingsTab.Pronouns;
                targetPage = MenuPage.Settings;
            }

            MenuPage previousPage = CurrentPage;
            CurrentPage = targetPage;

            bool isSubPage = targetPage != MenuPage.MainMenu;
            if (_backButtonObject != null)
            {
                _backButtonObject.SetActive(isSubPage);
            }

            if (_headerMediaButtonObj != null)
            {
                _headerMediaButtonObj.SetActive(targetPage == MenuPage.MainMenu);
                if (targetPage == MenuPage.MainMenu)
                {
                    UpdateHeaderMediaButtonVisual();
                }
            }

            if (_headerSettingsButtonObj != null)
            {
                _headerSettingsButtonObj.SetActive(targetPage == MenuPage.MainMenu);
            }

            UpdateHeaderBatteryIndicator(forceImmediate: targetPage == MenuPage.MainMenu);

            if (targetPage == MenuPage.RoomInfo)
            {
                RefreshRoomInfoScreen();
            }
            else if (targetPage == MenuPage.MapSettings)
            {
                RefreshMapSettingsUIState();
            }
            else if (targetPage == MenuPage.PlayerChecker)
            {
                RefreshPlayerCheckerScreen();
            }
            else if (targetPage == MenuPage.PlayerAdvancedInfo)
            {
                RefreshPlayerAdvancedInfoScreen();
            }
            else if (targetPage == MenuPage.Settings)
            {
                RefreshSettingsUIState();
                if (_activeSettingsTab == SettingsTab.Pronouns)
                {
                    RefreshPronounsScreen();
                }
            }
            else if (targetPage == MenuPage.AdvancedSettings)
            {
                RefreshAdvancedSettingsUIState();
            }
            else if (targetPage == MenuPage.Friends)
            {
                _pendingRemoveFriendUserId = null;
                if (_friendsConfirmOverlayRoot != null) _friendsConfirmOverlayRoot.SetActive(false);
                if (_friendsMainContentRoot != null) _friendsMainContentRoot.SetActive(true);
                RefreshFriendsScreen();
            }
            else if (targetPage == MenuPage.MainMenu)
            {
                RefreshMainMenuFriendsBadge();
                SyncMediaWidgetFromController();
            }

            if (_pageTransitionCoroutine != null)
            {
                StopCoroutine(_pageTransitionCoroutine);
                _pageTransitionCoroutine = null;
            }

            if (!animate)
            {
                foreach (KeyValuePair<MenuPage, GameObject> kvp in _pageObjects)
                {
                    bool active = kvp.Key == targetPage;
                    if (kvp.Value != null) kvp.Value.SetActive(active);
                    if (_pageCanvasGroups.TryGetValue(kvp.Key, out CanvasGroup cg) && cg != null)
                    {
                        cg.alpha = active ? 1f : 0f;
                    }
                    if (_pageRects.TryGetValue(kvp.Key, out RectTransform rt) && rt != null)
                    {
                        rt.anchoredPosition = Vector2.zero;
                        rt.localScale = Vector3.one;
                    }
                }
                return;
            }

            float slideDir = targetPage == MenuPage.MainMenu ? -1f : 1f;
            _pageTransitionCoroutine = StartCoroutine(AnimatePageTransitionRoutine(previousPage, targetPage, slideDir));
        }

        private IEnumerator AnimatePageTransitionRoutine(MenuPage fromPage, MenuPage toPage, float slideDirection)
        {
            foreach (KeyValuePair<MenuPage, GameObject> kvp in _pageObjects)
            {
                if (kvp.Key != toPage && kvp.Value != null)
                {
                    kvp.Value.SetActive(false);
                }
            }

            if (!_pageObjects.TryGetValue(toPage, out GameObject targetObj) || targetObj == null)
            {
                yield break;
            }

            targetObj.SetActive(true);
            _pageCanvasGroups.TryGetValue(toPage, out CanvasGroup targetCg);
            _pageRects.TryGetValue(toPage, out RectTransform targetRect);

            float elapsed = 0f;
            Vector2 startOffset = new Vector2(PageSlidePixels * slideDirection, 0f);

            while (elapsed < PageTransitionDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(elapsed / PageTransitionDuration);
                float eased = 1f - Mathf.Pow(1f - rawT, 3f);

                if (targetCg != null)
                {
                    targetCg.alpha = eased;
                }

                if (targetRect != null)
                {
                    targetRect.anchoredPosition = Vector2.Lerp(startOffset, Vector2.zero, eased);
                }

                yield return null;
            }

            if (targetCg != null) targetCg.alpha = 1f;
            if (targetRect != null)
            {
                targetRect.anchoredPosition = Vector2.zero;
            }

            _pageTransitionCoroutine = null;
        }

        private void OnMainMenuPlayerCheckerPressed()
        {
            if (PlayerCheckerSelector.Instance == null)
            {
                _currentInspectedPlayer = RoomInfoExporter.InspectPlayer(PhotonNetwork.LocalPlayer);
                SwitchToPage(MenuPage.PlayerChecker);
                return;
            }

            MenuActivationMode activeMode = CurrentActivationMode;
            MenuAnchorHand activeHand = AnchoredHand;

            CloseMenu();

            PlayerCheckerSelector.Instance.BeginSelection(
                activeMode,
                activeHand,
                onSelected: selectedData =>
                {
                    _currentInspectedPlayer = selectedData;
                    AnchoredHand = activeHand;
                    SwitchToPageAnimated(MenuPage.PlayerChecker, animate: false);
                    OpenMenu(activeMode);
                },
                onCancelled: () =>
                {
                    AnchoredHand = activeHand;
                    SwitchToPageAnimated(MenuPage.MainMenu, animate: false);
                    OpenMenu(activeMode);
                });
        }

        public void OpenPlayerCheckerForPlayer(Player photonPlayer)
        {
            _currentInspectedPlayer = RoomInfoExporter.InspectPlayer(photonPlayer);
            SwitchToPage(MenuPage.PlayerChecker);
        }

        private void OnMuteAllRoomPressed()
        {
            bool nextMuted = !RoomInfoExporter.AreAllOtherPlayersMuted;
            RoomInfoExporter.SetAllOtherPlayersMuted(nextMuted);
            RefreshRoomInfoScreen();
        }

        private void OnSaveRoomInfoPressed()
        {
            bool saved = RoomInfoExporter.SaveCurrentRoomInfoToFile(out _);
            if (saved)
            {
                PlaySaveConfirmationFeedback();
                if (_saveFeedbackCoroutine != null)
                {
                    StopCoroutine(_saveFeedbackCoroutine);
                }
                _saveFeedbackCoroutine = StartCoroutine(ShowSavedFeedbackRoutine());
            }
        }

        private IEnumerator ShowSavedFeedbackRoutine()
        {
            if (_saveRoomInfoButtonLabel != null)
            {
                _saveRoomInfoButtonLabel.text = "Saved!";
                _saveRoomInfoButtonLabel.color = _activeTheme.IsLightTheme
                    ? new Color(0.05f, 0.58f, 0.28f, 1f)
                    : new Color(0.40f, 0.98f, 0.68f, 1f);
            }

            yield return new WaitForSecondsRealtime(1.5f);

            if (_saveRoomInfoButtonLabel != null)
            {
                _saveRoomInfoButtonLabel.text = "Save Room Info";
                _saveRoomInfoButtonLabel.color = _activeTheme.PrimaryText;
            }
            _saveFeedbackCoroutine = null;
        }

        // =====================================================================
        // 10. Dynamic Screen Refreshers (Footer, Room Info, Player Checker)
        // =====================================================================
        private void UpdateSmoothedFpsAndFooter()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f && dt < 1f)
            {
                _smoothedDeltaTime += (dt - _smoothedDeltaTime) * 0.08f;
            }

            if (!IsOpen) return;

            _footerRefreshTimer -= dt;
            if (_footerRefreshTimer > 0f) return;
            _footerRefreshTimer = 0.50f;

            int fps = Mathf.Clamp(Mathf.RoundToInt(1f / Mathf.Max(0.0005f, _smoothedDeltaTime)), 1, 999);
            int pingMs = 0;
            try
            {
                if (PhotonNetwork.InRoom || PhotonNetwork.IsConnected)
                {
                    pingMs = PhotonNetwork.GetPing();
                }
            }
            catch
            {
                pingMs = 0;
            }

            if (_fpsCounterText != null && fps != _lastDisplayedFps)
            {
                _lastDisplayedFps = fps;
                _fpsCounterText.text = $"({fps} FPS)";
            }

            if (_pingCounterText != null && pingMs != _lastDisplayedPing)
            {
                _lastDisplayedPing = pingMs;
                _pingCounterText.text = $"({pingMs} MS)";
            }
        }

        private void RefreshRoomInfoScreen()
        {
            if (_roomHeaderCodeText != null)
            {
                _roomHeaderCodeText.text = RoomInfoExporter.GetFormattedRoomHeader();
            }

            if (_roomGameModeSubText != null)
            {
                _roomGameModeSubText.text = RoomInfoExporter.GetActiveGameModeLabel();
            }

            if (_roomMuteAllButtonLabel != null)
            {
                bool allMuted = RoomInfoExporter.AreAllOtherPlayersMuted;
                _roomMuteAllButtonLabel.text = allMuted ? "Unmute All" : "Mute All";
                _roomMuteAllButtonLabel.color = _activeTheme.PrimaryText;
            }
            if (_roomMuteAllButton != null)
            {
                bool allMuted = RoomInfoExporter.AreAllOtherPlayersMuted;
                _roomMuteAllButton.NormalBgColor = allMuted ? _activeTheme.CardHoverBg : _activeTheme.CardBg;
                _roomMuteAllButton.NormalBorderColor = allMuted ? _activeTheme.CardGlowBorder : _activeTheme.CardBorder;
                _roomMuteAllButton.ApplyVisualState();
            }

            Player[] activePlayers = RoomInfoExporter.GetActiveRoomPlayers(20);
            int totalPlayers = activePlayers.Length;
            bool needsPagination = totalPlayers > 10;

            if (!needsPagination)
            {
                _roomInfoPageIndex = 0;
            }
            else
            {
                _roomInfoPageIndex = Mathf.Clamp(_roomInfoPageIndex, 0, 1);
            }

            if (_roomPrevPageBtnObj != null) _roomPrevPageBtnObj.SetActive(needsPagination);
            if (_roomNextPageBtnObj != null) _roomNextPageBtnObj.SetActive(needsPagination);
            if (_roomPageIndicatorTmp != null)
            {
                _roomPageIndicatorTmp.gameObject.SetActive(needsPagination);
                _roomPageIndicatorTmp.text = $"{_roomInfoPageIndex + 1} / 2";
            }

            // Spacious 2-column x 5-row grid (10 players max per page)
            const int maxRowsPerCol = 5;
            const int playersPerPage = 10;
            int pageStartIndex = _roomInfoPageIndex * playersPerPage;

            float colWidth = 258f;
            float colGap = 16f;
            float startX = (PanelWidth - (colWidth * 2f + colGap)) * 0.5f; // 22px
            float startY = -128f;
            float pillHeight = 34f;
            float rowStepY = 40f;

            for (int i = 0; i < _playerSlots.Length; i++)
            {
                PlayerSlotUI slot = _playerSlots[i];
                if (slot.RootObject == null) continue;

                int dataIndex = pageStartIndex + i;
                if (i < playersPerPage && dataIndex < totalPlayers)
                {
                    Player plr = activePlayers[dataIndex];
                    slot.AssignedPlayer = plr;
                    _playerSlots[i] = slot;

                    int colIndex = i / maxRowsPerCol;
                    int rowIndex = i % maxRowsPerCol;

                    float x = startX + colIndex * (colWidth + colGap);
                    float y = startY - rowIndex * rowStepY;

                    slot.Rect.anchoredPosition = new Vector2(x, y);
                    slot.Rect.sizeDelta = new Vector2(colWidth, pillHeight);
                    slot.NameLabel.text = RoomInfoExporter.SanitizeText(plr.NickName, 18);

                    if (!slot.RootObject.activeSelf)
                    {
                        slot.RootObject.SetActive(true);
                    }
                    slot.Button.SyncColliderSize();
                }
                else
                {
                    slot.AssignedPlayer = null;
                    _playerSlots[i] = slot;
                    if (slot.RootObject.activeSelf)
                    {
                        slot.RootObject.SetActive(false);
                    }
                }
            }
        }

        private void RefreshPlayerCheckerScreen()
        {
            PlayerCheckerData data = _currentInspectedPlayer ?? RoomInfoExporter.InspectPlayer(PhotonNetwork.LocalPlayer);
            if (_currentInspectedPlayer == null)
            {
                _currentInspectedPlayer = data;
            }

            if (_checkerNameText != null)
            {
                _checkerNameText.text = $"Name : <color={_activeTheme.PrimaryHex}>{data.Name}</color>";
            }

            if (_checkerUserIdText != null)
            {
                _checkerUserIdText.text = $"UserID : <color={_activeTheme.SecondaryHex}>{data.UserId}</color>";
            }

            if (_checkerCreatedDateText != null)
            {
                string createdDate = RoomInfoExporter.GetOrFetchAccountCreationDate(data, OnAccountCreationDateFetched);
                string dateHex = createdDate.IndexOf('-') >= 0 ? _activeTheme.PrimaryHex : _activeTheme.SecondaryHex;
                _checkerCreatedDateText.text = $"Created : <color={dateHex}>{createdDate}</color>";
            }

            if (_checkerColorCodeText != null)
            {
                _checkerColorCodeText.text = $"Color Code : <color={_activeTheme.PrimaryHex}>{data.FormattedColorCode}</color>";
            }

            string pronouns = !string.IsNullOrEmpty(data.Pronouns)
                ? data.Pronouns
                : FriendsManager.GetPlayerPronouns(data.PhotonPlayer);

            bool hasPronouns = !string.IsNullOrEmpty(pronouns);
            if (_checkerPronounsText != null)
            {
                _checkerPronounsText.gameObject.SetActive(hasPronouns);
                if (hasPronouns)
                {
                    _checkerPronounsText.text = $"Pronouns : <color={_activeTheme.PrimaryHex}>{pronouns}</color>";
                }
            }

            if (_checkerBadgesText != null)
            {
                _checkerBadgesText.text = $"CC Badges : <color={_activeTheme.SecondaryHex}>{data.AvailableBadges}</color>";
                RectTransform badgesRect = _checkerBadgesText.GetComponent<RectTransform>();
                if (badgesRect != null)
                {
                    badgesRect.anchoredPosition = hasPronouns ? new Vector2(26f, -280f) : new Vector2(26f, -242f);
                }
            }

            if (_checkerColorPreviewBox != null)
            {
                _checkerColorPreviewBox.color = data.RawColor;
            }

            if (_checkerColorPreviewGlow != null)
            {
                Color borderCol = Color.Lerp(data.RawColor, _activeTheme.CardBorder, 0.35f);
                borderCol.a = 0.95f;
                _checkerColorPreviewGlow.color = borderCol;
            }

            RefreshLocateTrackButtonLabel();
            RefreshAddFriendButtonState(data);
        }

        private void OnAccountCreationDateFetched(string userId, string dateStr)
        {
            if (_checkerCreatedDateText == null || _currentInspectedPlayer == null) return;
            if (!string.Equals(_currentInspectedPlayer.UserId, userId, StringComparison.OrdinalIgnoreCase)) return;

            string safeDate = string.IsNullOrEmpty(dateStr) ? "Unavailable" : dateStr;
            string dateHex = safeDate.IndexOf('-') >= 0 ? _activeTheme.PrimaryHex : _activeTheme.SecondaryHex;
            _checkerCreatedDateText.text = $"Created : <color={dateHex}>{safeDate}</color>";
        }

        // =====================================================================
        // 11. Complete UI Hierarchy Construction (All Screens)
        // =====================================================================
        private void EnsureEventSystemAvailable()
        {
            if (EventSystem.current != null) return;

            GameObject esObj = new GameObject("GorillaPad_EventSystem");
            esObj.transform.SetParent(transform, false);
            esObj.AddComponent<EventSystem>();

            try
            {
                esObj.AddComponent<InputSystemUIInputModule>();
            }
            catch
            {
                esObj.AddComponent<StandaloneInputModule>();
            }
        }

        private void BuildCompleteMenuHierarchy()
        {
            _allThemedButtons.Clear();
            _allThemedIcons.Clear();
            _marqueeEdgeFadeImages.Clear();
            _themedCardsBg.Clear();
            _themedCardsBorder.Clear();
            _monospaceTexts.Clear();
            _advAccessoryCountTexts.Clear();
            _advTableDividers.Clear();
            _pageObjects.Clear();
            _pageCanvasGroups.Clear();
            _pageRects.Clear();

            // 1. Canvas Root
            _canvasObject = new GameObject("GorillaPad_Canvas");
            _canvasObject.transform.SetParent(transform, false);

            _canvas = _canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 1000;

            _canvasScaler = _canvasObject.AddComponent<CanvasScaler>();
            _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _canvasScaler.referenceResolution = new Vector2(1600f, 920f);

            _graphicRaycaster = _canvasObject.AddComponent<GraphicRaycaster>();

            // 2. Main Menu Frame (#0D0E11 Flat Matte Base with 1px #23262E Border)
            GameObject panelObj = CreateUIObject("MainPanel", _canvasObject.transform);
            _panelRect = panelObj.GetComponent<RectTransform>();
            _panelRect.sizeDelta = new Vector2(PanelWidth, _currentPanelHeight);
            _panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            _panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            _panelRect.pivot = new Vector2(0.5f, 0.5f);
            _panelRect.anchoredPosition = Vector2.zero;

            _mainPanelCanvasGroup = panelObj.AddComponent<CanvasGroup>();
            _mainPanelCanvasGroup.alpha = 1f;

            _mainPanelBgImage = panelObj.AddComponent<Image>();
            ConfigureSlicedImage(_mainPanelBgImage, _roundedPanelFillSprite, _activeTheme.PanelBg);

            GameObject panelBorderObj = CreateUIObject("MainPanelBorder", panelObj.transform);
            StretchFull(panelBorderObj.GetComponent<RectTransform>());
            _mainPanelBorderImage = panelBorderObj.AddComponent<Image>();
            ConfigureSlicedImage(_mainPanelBorderImage, _roundedPanelBorderSprite, _activeTheme.PanelBorder);
            _mainPanelBorderImage.raycastTarget = false;

            // 3. Shared Header
            BuildSharedHeader(panelObj.transform);

            // 4. Shared Bottom-Anchored Footer ("(FPS)  (MS)  v1.0.0")
            BuildSharedFooter(panelObj.transform);

            // 5. All Screens
            _pageMainMenu = CreatePageContainer(MenuPage.MainMenu, "Screen1_MainMenu", panelObj.transform);
            _pageRoomInfo = CreatePageContainer(MenuPage.RoomInfo, "Screen2_RoomInfo", panelObj.transform);
            _pageMapSettings = CreatePageContainer(MenuPage.MapSettings, "Screen3_MapSettings", panelObj.transform);
            _pagePlayerChecker = CreatePageContainer(MenuPage.PlayerChecker, "Screen4_PlayerChecker", panelObj.transform);
            _pageSettings = CreatePageContainer(MenuPage.Settings, "Screen5_Settings", panelObj.transform);
            _pageAdvancedSettings = CreatePageContainer(MenuPage.AdvancedSettings, "Screen6_AdvancedSettings", panelObj.transform);
            _pagePlayerAdvancedInfo = CreatePageContainer(MenuPage.PlayerAdvancedInfo, "Screen7_PlayerAdvancedInfo", panelObj.transform);
            _pageFriends = CreatePageContainer(MenuPage.Friends, "Screen8_Friends", panelObj.transform);
            _pagePronouns = CreatePageContainer(MenuPage.Pronouns, "Screen9_Pronouns", panelObj.transform);

            BuildScreen1MainMenu(_pageMainMenu.transform);
            BuildScreen2RoomInfo(_pageRoomInfo.transform);
            BuildScreen3MapSettings(_pageMapSettings.transform);
            BuildScreen4PlayerChecker(_pagePlayerChecker.transform);
            BuildScreen5Settings(_pageSettings.transform);
            BuildScreenAdvancedSettings(_pageAdvancedSettings.transform);
            BuildScreenPlayerAdvancedInfo(_pagePlayerAdvancedInfo.transform);
            BuildScreen8Friends(_pageFriends.transform);

            SwitchToPageAnimated(MenuPage.MainMenu, animate: false);
        }

        private void BuildSharedHeader(Transform parent)
        {
            _backButtonObject = CreateCircularBackButton(parent, new Vector2(20f, -16f), 36f, () =>
            {
                if (CurrentPage == MenuPage.AdvancedSettings)
                    SwitchToPage(MenuPage.Settings);
                else if (CurrentPage == MenuPage.PlayerAdvancedInfo)
                    SwitchToPage(MenuPage.PlayerChecker);
                else
                    SwitchToPage(MenuPage.MainMenu);
            });

            // Top-Left Main Menu Music Note Toggle (matching the Settings gear button shape & border)
            _headerMediaButton = CreateStyledButton(
                parent,
                "Btn_HeaderMediaToggle",
                string.Empty,
                MenuIconType.MusicNote,
                MenuButtonStyle.PillButton,
                new Vector2(20f, -16f),
                new Vector2(36f, 36f),
                fontSize: 12f,
                iconSize: 19f,
                onClick: ToggleMediaControl,
                centerAlignText: true);

            Transform mediaIconTr = _headerMediaButton.transform.Find("Icon");
            if (mediaIconTr != null)
            {
                RectTransform icRect = mediaIconTr.GetComponent<RectTransform>();
                icRect.anchorMin = new Vector2(0.5f, 0.5f);
                icRect.anchorMax = new Vector2(0.5f, 0.5f);
                icRect.pivot = new Vector2(0.5f, 0.5f);
                icRect.anchoredPosition = Vector2.zero;
                _headerMediaIconImage = mediaIconTr.GetComponent<Image>();
                if (_headerMediaIconImage != null)
                {
                    _allThemedIcons.Remove(_headerMediaIconImage);
                }
            }
            _headerMediaButtonObj = _headerMediaButton.gameObject;
            UpdateHeaderMediaButtonVisual();

            _headerTitleTmp = CreateTMPText(
                "HeaderTitle",
                parent,
                "GorillaPad",
                24.5f,
                PrimaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 17f,
                maxFontSize: 24.5f,
                useMonospaceFont: false);
            _titleRect = _headerTitleTmp.GetComponent<RectTransform>();
            _titleRect.anchorMin = new Vector2(0.5f, 1f);
            _titleRect.anchorMax = new Vector2(0.5f, 1f);
            _titleRect.pivot = new Vector2(0.5f, 1f);
            _titleRect.anchoredPosition = new Vector2(0f, -15f);
            _titleRect.sizeDelta = new Vector2(200f, 38f);
            _headerTitleTmp.characterSpacing = 0.4f;

            // Top-Right Conditional VR Headset Battery Indicator (to the left of Settings Gear)
            _headerBatteryGroupObj = CreateUIObject("HeaderBatteryGroup", parent);
            SetTopLeftRect(_headerBatteryGroupObj.GetComponent<RectTransform>(), new Vector2(PanelWidth - 156f, -21f), new Vector2(90f, 26f));

            GameObject batOutlineObj = CreateUIObject("BatteryOutline", _headerBatteryGroupObj.transform);
            SetTopLeftRect(batOutlineObj.GetComponent<RectTransform>(), new Vector2(0f, -5f), new Vector2(32f, 16f));
            _headerBatteryOutlineImg = batOutlineObj.AddComponent<Image>();
            _headerBatteryOutlineImg.sprite = _batteryOutlineSprite;
            _headerBatteryOutlineImg.color = PrimaryTextColor;
            _headerBatteryOutlineImg.raycastTarget = false;
            _primaryThemedIcons.Add(_headerBatteryOutlineImg);

            GameObject batFillObj = CreateUIObject("BatteryFill", batOutlineObj.transform);
            _headerBatteryFillRect = batFillObj.GetComponent<RectTransform>();
            _headerBatteryFillRect.anchorMin = new Vector2(0f, 0.5f);
            _headerBatteryFillRect.anchorMax = new Vector2(0f, 0.5f);
            _headerBatteryFillRect.pivot = new Vector2(0f, 0.5f);
            _headerBatteryFillRect.anchoredPosition = new Vector2(3f, 0f);
            _headerBatteryFillRect.sizeDelta = new Vector2(22f, 10f);
            _headerBatteryFillImg = batFillObj.AddComponent<Image>();
            _headerBatteryFillImg.color = PrimaryTextColor;
            _headerBatteryFillImg.raycastTarget = false;

            _headerBatteryText = CreateTMPText(
                "BatteryPercentText",
                _headerBatteryGroupObj.transform,
                "%100",
                15f,
                PrimaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 11f,
                maxFontSize: 15f,
                useMonospaceFont: true);
            SetTopLeftRect(_headerBatteryText.GetComponent<RectTransform>(), new Vector2(37f, -1f), new Vector2(52f, 24f));
            _headerBatteryGroupObj.SetActive(false);

            // Top-Right Compact Rounded Gear Icon Button -> opens Settings
            MenuButton headerGearBtn = CreateStyledButton(
                parent,
                "Btn_HeaderSettingsGear",
                string.Empty,
                MenuIconType.SettingsGear,
                MenuButtonStyle.PillButton,
                new Vector2(PanelWidth - 56f, -16f),
                new Vector2(36f, 36f),
                fontSize: 12f,
                iconSize: 19f,
                onClick: () => SwitchToPage(MenuPage.Settings),
                centerAlignText: true);

            Transform gearIconTr = headerGearBtn.transform.Find("Icon");
            if (gearIconTr != null)
            {
                RectTransform icRect = gearIconTr.GetComponent<RectTransform>();
                icRect.anchorMin = new Vector2(0.5f, 0.5f);
                icRect.anchorMax = new Vector2(0.5f, 0.5f);
                icRect.pivot = new Vector2(0.5f, 0.5f);
                icRect.anchoredPosition = Vector2.zero;
                Image gearIconImg = gearIconTr.GetComponent<Image>();
                if (gearIconImg != null)
                {
                    _allThemedIcons.Remove(gearIconImg);
                    _primaryThemedIcons.Add(gearIconImg);
                }
            }
            _headerSettingsButtonObj = headerGearBtn.gameObject;

            // Razor-thin 1px horizontal divider
            GameObject dividerObj = CreateUIObject("HeaderDivider", parent);
            RectTransform divRect = dividerObj.GetComponent<RectTransform>();
            SetTopLeftRect(divRect, new Vector2(20f, -68f), new Vector2(PanelWidth - 40f, 1.0f));
            _headerDividerImage = dividerObj.AddComponent<Image>();
            _headerDividerImage.color = _activeTheme.Divider;
            _headerDividerImage.raycastTarget = false;
        }

        private void BuildSharedFooter(Transform parent)
        {
            // Strict 3-column bottom footer on EVERY screen:
            // Left: (FPS) | Center: (MS) | Right: v1.1 — generous spacing, zero overlap.
            _fpsCounterText = CreateTMPText(
                "FooterFPS",
                parent,
                "(90 FPS)",
                17f,
                SecondaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 12f,
                maxFontSize: 17f,
                useMonospaceFont: true);
            _fpsCounterText.characterSpacing = 1.0f;
            SetBottomLeftRect(_fpsCounterText.GetComponent<RectTransform>(), new Vector2(26f, 14f), new Vector2(150f, 24f));

            _pingCounterText = CreateTMPText(
                "FooterPing",
                parent,
                "(24 MS)",
                17f,
                SecondaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 12f,
                maxFontSize: 17f,
                useMonospaceFont: true);
            _pingCounterText.characterSpacing = 1.0f;
            RectTransform pingRect = _pingCounterText.GetComponent<RectTransform>();
            pingRect.anchorMin = new Vector2(0.5f, 0f);
            pingRect.anchorMax = new Vector2(0.5f, 0f);
            pingRect.pivot = new Vector2(0.5f, 0f);
            pingRect.anchoredPosition = new Vector2(0f, 14f);
            pingRect.sizeDelta = new Vector2(140f, 24f);

            TextMeshProUGUI versionTmp = CreateTMPText(
                "FooterVersion",
                parent,
                PluginInfo.DisplayVersion,
                17f,
                SecondaryTextColor,
                TextAlignmentOptions.MidlineRight,
                enableAutoSize: true,
                minFontSize: 12f,
                maxFontSize: 17f,
                useMonospaceFont: true);
            versionTmp.characterSpacing = 1.2f;
            SetBottomRightRect(versionTmp.GetComponent<RectTransform>(), new Vector2(-26f, 14f), new Vector2(150f, 24f));
        }

        // =====================================================================
        // Screen 1: Main Menu (Hero Clock Row + 2x2 Grid + Lowered Media Control)
        // =====================================================================
        private void BuildScreen1MainMenu(Transform pageRoot)
        {
            float sideMargin = 20f;
            float contentW = PanelWidth - sideMargin * 2f; // 536px

            // 1. Centered Hero Clock Row symmetrically centered between divider (-68f) and 2x2 grid (-138f)
            GameObject clockHeroGroup = CreateUIObject("MainMenuHeroClock", pageRoot);
            _clockHeroRect = clockHeroGroup.GetComponent<RectTransform>();
            SetTopLeftRect(_clockHeroRect, new Vector2(sideMargin, -81f), new Vector2(contentW, 44f));

            HorizontalLayoutGroup clockLayout = clockHeroGroup.AddComponent<HorizontalLayoutGroup>();
            clockLayout.childAlignment = TextAnchor.MiddleCenter;
            clockLayout.spacing = 12f;
            clockLayout.padding = new RectOffset(0, 0, 0, 0);
            clockLayout.childControlWidth = false;
            clockLayout.childControlHeight = false;
            clockLayout.childForceExpandWidth = false;
            clockLayout.childForceExpandHeight = false;
            clockLayout.childScaleWidth = false;
            clockLayout.childScaleHeight = false;

            // Small crisp analog clock icon (1:1 aspect ratio) on the left of the digital time
            GameObject analogFaceObj = CreateUIObject("HeroAnalogClockFace", clockHeroGroup.transform);
            RectTransform faceRect = analogFaceObj.GetComponent<RectTransform>();
            faceRect.localScale = Vector3.one;
            faceRect.sizeDelta = new Vector2(28f, 28f);
            LayoutElement faceLayout = analogFaceObj.AddComponent<LayoutElement>();
            faceLayout.minWidth = 28f;
            faceLayout.minHeight = 28f;
            faceLayout.preferredWidth = 28f;
            faceLayout.preferredHeight = 28f;

            Image faceImg = analogFaceObj.AddComponent<Image>();
            faceImg.sprite = _analogClockFaceSprite;
            faceImg.preserveAspect = true;
            faceImg.color = PrimaryTextColor;
            faceImg.raycastTarget = false;
            _primaryThemedIcons.Add(faceImg);

            GameObject hourObj = CreateUIObject("ClockHourHand", analogFaceObj.transform);
            _clockHourHandRect = hourObj.GetComponent<RectTransform>();
            _clockHourHandRect.anchorMin = new Vector2(0.5f, 0.5f);
            _clockHourHandRect.anchorMax = new Vector2(0.5f, 0.5f);
            _clockHourHandRect.pivot = new Vector2(0.5f, 0.14f);
            _clockHourHandRect.anchoredPosition = Vector2.zero;
            _clockHourHandRect.sizeDelta = new Vector2(2.8f, 7.6f);
            Image hourImg = hourObj.AddComponent<Image>();
            hourImg.sprite = _clockHandSprite;
            hourImg.color = PrimaryTextColor;
            hourImg.raycastTarget = false;
            _primaryThemedIcons.Add(hourImg);

            GameObject minObj = CreateUIObject("ClockMinuteHand", analogFaceObj.transform);
            _clockMinuteHandRect = minObj.GetComponent<RectTransform>();
            _clockMinuteHandRect.anchorMin = new Vector2(0.5f, 0.5f);
            _clockMinuteHandRect.anchorMax = new Vector2(0.5f, 0.5f);
            _clockMinuteHandRect.pivot = new Vector2(0.5f, 0.12f);
            _clockMinuteHandRect.anchoredPosition = Vector2.zero;
            _clockMinuteHandRect.sizeDelta = new Vector2(2.1f, 10.4f);
            Image minImg = minObj.AddComponent<Image>();
            minImg.sprite = _clockHandSprite;
            minImg.color = PrimaryTextColor;
            minImg.raycastTarget = false;
            _primaryThemedIcons.Add(minImg);

            // Large prominent Digital Local Time (strict 1:1 uniform scale, balanced sizing)
            _clockDigitalTmp = CreateTMPText(
                "HeroDigitalClock",
                clockHeroGroup.transform,
                "00:00",
                29f,
                PrimaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: false,
                minFontSize: 22f,
                maxFontSize: 29f,
                useMonospaceFont: true);
            _clockDigitalTmp.characterSpacing = 0f;
            RectTransform digRect = _clockDigitalTmp.GetComponent<RectTransform>();
            digRect.localScale = Vector3.one;
            digRect.sizeDelta = new Vector2(140f, 36f);
            ContentSizeFitter digFitter = _clockDigitalTmp.gameObject.AddComponent<ContentSizeFitter>();
            digFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            digFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            UpdateHeaderClock(forceLayoutRebuild: true);

            // 2. Symmetrical 2x2 Main Menu Navigation Grid:
            // Top-Left: Room Info      | Top-Right: Player Checker
            // Bottom-Left: Map Settings | Bottom-Right: Friends
            float colGap = 14f;
            float gridBtnW = (contentW - colGap) * 0.5f; // 261px
            float gridBtnH = 48f;
            float row1Y = -138f;
            float row2Y = -198f;
            float col1X = sideMargin;
            float col2X = sideMargin + gridBtnW + colGap;

            CreateStyledButton(
                pageRoot,
                "Btn_RoomInfo",
                "Room Info",
                MenuIconType.None,
                MenuButtonStyle.PrimaryCard,
                new Vector2(col1X, row1Y),
                new Vector2(gridBtnW, gridBtnH),
                fontSize: 19f,
                iconSize: 0f,
                onClick: () => SwitchToPage(MenuPage.RoomInfo),
                centerAlignText: true);

            CreateStyledButton(
                pageRoot,
                "Btn_PlayerChecker",
                "Player Checker",
                MenuIconType.None,
                MenuButtonStyle.PrimaryCard,
                new Vector2(col2X, row1Y),
                new Vector2(gridBtnW, gridBtnH),
                fontSize: 19f,
                iconSize: 0f,
                onClick: OnMainMenuPlayerCheckerPressed,
                centerAlignText: true);

            CreateStyledButton(
                pageRoot,
                "Btn_MapSettings",
                "Map Settings",
                MenuIconType.None,
                MenuButtonStyle.PrimaryCard,
                new Vector2(col1X, row2Y),
                new Vector2(gridBtnW, gridBtnH),
                fontSize: 19f,
                iconSize: 0f,
                onClick: () => SwitchToPage(MenuPage.MapSettings),
                centerAlignText: true);

            MenuButton friendsBtn = CreateStyledButton(
                pageRoot,
                "Btn_Friends",
                "Friends",
                MenuIconType.None,
                MenuButtonStyle.PrimaryCard,
                new Vector2(col2X, row2Y),
                new Vector2(gridBtnW, gridBtnH),
                fontSize: 19f,
                iconSize: 0f,
                onClick: () => SwitchToPage(MenuPage.Friends),
                centerAlignText: true);

            // Subtle notification dot on Friends card when incoming requests are waiting
            GameObject dotObj = CreateUIObject("FriendsNotifyDot", friendsBtn.transform);
            RectTransform dotRect = dotObj.GetComponent<RectTransform>();
            dotRect.anchorMin = new Vector2(1f, 0.5f);
            dotRect.anchorMax = new Vector2(1f, 0.5f);
            dotRect.pivot = new Vector2(1f, 0.5f);
            dotRect.anchoredPosition = new Vector2(-16f, 0f);
            dotRect.sizeDelta = new Vector2(8f, 8f);
            Image dotImg = dotObj.AddComponent<Image>();
            dotImg.sprite = _circleFillSprite;
            dotImg.color = new Color(0.24f, 0.94f, 0.52f, 0.98f);
            dotImg.raycastTarget = false;
            _mainMenuFriendsBadgeDot = dotObj;
            RefreshMainMenuFriendsBadge();

            // 3. Lowered Media Control Section (Album Cover on Left, Text + Controls on Right)
            BuildFramelessMediaControlWidget(pageRoot);
        }

        private void RefreshMainMenuFriendsBadge()
        {
            if (_mainMenuFriendsBadgeDot != null)
            {
                bool hasIncoming = FriendsManager.IncomingCount > 0;
                if (_mainMenuFriendsBadgeDot.activeSelf != hasIncoming)
                {
                    _mainMenuFriendsBadgeDot.SetActive(hasIncoming);
                }
            }
        }

        private void BuildFramelessMediaControlWidget(Transform pageRoot)
        {
            float mediaW = PanelWidth - 36f; // 540px
            _mediaWidgetRoot = CreateUIObject("FramelessMediaControl", pageRoot);
            RectTransform mediaRootRect = _mediaWidgetRoot.GetComponent<RectTransform>();
            // 2x2 grid ends at -246f; start Media Control cleanly at -276f (30px breathing room)
            SetTopLeftRect(mediaRootRect, new Vector2(18f, -276f), new Vector2(mediaW, 190f));

            _mediaWidgetCanvasGroup = _mediaWidgetRoot.AddComponent<CanvasGroup>();
            _mediaWidgetCanvasGroup.alpha = ConfigManager.MediaControlEnabled ? 1f : 0f;

            // LEFT SIDE: Larger Balanced Album Cover Square (170x170px, shifted right) + Thin Black Outline + Dominant-Color Ambient Glow
            const float coverSize = 170f;
            const float coverLeftX = 22f; // Balanced inner margin away from panel left border
            const float coverTopY = -10f;

            float glowSize = Mathf.Round(coverSize * 1.44f); // ~245x245px (fits cleanly below grid & above footer)
            float glowOffset = (glowSize - coverSize) * 0.5f;
            GameObject glowObj = CreateUIObject("AlbumAmbientGlow", _mediaWidgetRoot.transform);
            glowObj.transform.SetAsFirstSibling();
            RectTransform glowRect = glowObj.GetComponent<RectTransform>();
            SetTopLeftRect(glowRect, new Vector2(coverLeftX - glowOffset, coverTopY + glowOffset), new Vector2(glowSize, glowSize));
            _mediaAmbientGlowImage = glowObj.AddComponent<Image>();
            _mediaAmbientGlowImage.sprite = _radialAmbientGlowSprite;
            Color initGlow = MediaController.Instance != null
                ? MediaController.Instance.SmoothedAmbientGlowColor
                : new Color(0.75f, 0.78f, 0.88f, 0.24f);
            initGlow.a = Mathf.Min(initGlow.a, _activeTheme.IsLightTheme ? 0.14f : 0.24f);
            _mediaAmbientGlowImage.color = initGlow;
            _mediaAmbientGlowImage.raycastTarget = false;

            GameObject coverMaskObj = CreateUIObject("AlbumCoverMask", _mediaWidgetRoot.transform);
            RectTransform coverMaskRect = coverMaskObj.GetComponent<RectTransform>();
            SetTopLeftRect(coverMaskRect, new Vector2(coverLeftX, coverTopY), new Vector2(coverSize, coverSize));

            Image maskImage = coverMaskObj.AddComponent<Image>();
            ConfigureSlicedImage(maskImage, _roundedCardFillSprite, Color.white);
            maskImage.raycastTarget = false;

            Mask coverMask = coverMaskObj.AddComponent<Mask>();
            coverMask.showMaskGraphic = true;

            GameObject coverArtObj = CreateUIObject("AlbumCoverArt", coverMaskObj.transform);
            StretchFull(coverArtObj.GetComponent<RectTransform>());
            _mediaAlbumCoverImage = coverArtObj.AddComponent<Image>();
            _mediaAlbumCoverImage.preserveAspect = false;
            _mediaAlbumCoverImage.raycastTarget = false;
            if (MediaController.Instance != null && MediaController.Instance.CurrentCoverSprite != null)
            {
                _mediaAlbumCoverImage.sprite = MediaController.Instance.CurrentCoverSprite;
            }

            GameObject coverOutlineObj = CreateUIObject("AlbumCoverBlackOutline", _mediaWidgetRoot.transform);
            RectTransform coverOutlineRect = coverOutlineObj.GetComponent<RectTransform>();
            SetTopLeftRect(coverOutlineRect, new Vector2(coverLeftX - 1f, coverTopY + 1f), new Vector2(coverSize + 2f, coverSize + 2f));
            Image coverOutlineImg = coverOutlineObj.AddComponent<Image>();
            ConfigureSlicedImage(coverOutlineImg, _roundedCoverBlackOutlineSprite, new Color(0f, 0f, 0f, 0.98f));
            coverOutlineImg.raycastTarget = false;

            glowObj.transform.SetAsFirstSibling();

            // RIGHT SIDE: Transparent-Backed Scrolling Track Info + Playback Buttons
            float rightColumnX = coverLeftX + coverSize + 20f;
            float rightColumnW = mediaW - rightColumnX - 10f;

            _mediaTitleMarquee = CreateMarqueeRow(
                _mediaWidgetRoot.transform,
                "Marquee_Title",
                "Waiting for Media...",
                new Vector2(rightColumnX, -18f),
                new Vector2(rightColumnW, 32f),
                fontSize: 23.5f,
                color: PrimaryTextColor,
                bold: false);

            _mediaAlbumMarquee = CreateMarqueeRow(
                _mediaWidgetRoot.transform,
                "Marquee_Album",
                "Album",
                new Vector2(rightColumnX, -52f),
                new Vector2(rightColumnW, 25f),
                fontSize: 18.5f,
                color: SecondaryTextColor,
                bold: false);

            _mediaArtistMarquee = CreateMarqueeRow(
                _mediaWidgetRoot.transform,
                "Marquee_Artist",
                "Artist",
                new Vector2(rightColumnX, -78f),
                new Vector2(rightColumnW, 22f),
                fontSize: 16f,
                color: SecondaryTextColor,
                bold: false);

            float controlsCenterX = rightColumnX + rightColumnW * 0.5f;
            float controlsTopY = -120f;
            float iconBtnSize = 40f;
            float iconDrawSize = 30f;
            float controlsSpacing = 62f;

            CreateFramelessIconButton(
                _mediaWidgetRoot.transform,
                "Btn_MediaPrev",
                MenuIconType.MediaPrev,
                new Vector2(controlsCenterX - controlsSpacing - iconBtnSize * 0.5f, controlsTopY),
                new Vector2(iconBtnSize, iconBtnSize),
                iconDrawSize,
                onClick: () => MediaController.Instance?.PreviousTrack(),
                out _);

            CreateFramelessIconButton(
                _mediaWidgetRoot.transform,
                "Btn_MediaPlayPause",
                MenuIconType.MediaPlay,
                new Vector2(controlsCenterX - iconBtnSize * 0.5f, controlsTopY - 2f),
                new Vector2(iconBtnSize + 4f, iconBtnSize + 4f),
                iconDrawSize + 4f,
                onClick: () => MediaController.Instance?.TogglePlayPause(),
                out _mediaPlayPauseIconImage);

            CreateFramelessIconButton(
                _mediaWidgetRoot.transform,
                "Btn_MediaNext",
                MenuIconType.MediaNext,
                new Vector2(controlsCenterX + controlsSpacing - iconBtnSize * 0.5f, controlsTopY),
                new Vector2(iconBtnSize, iconBtnSize),
                iconDrawSize,
                onClick: () => MediaController.Instance?.NextTrack(),
                out _);

            _mediaWidgetRoot.SetActive(ConfigManager.MediaControlEnabled);
        }

        private MarqueeText CreateMarqueeRow(
            Transform parent,
            string name,
            string initialText,
            Vector2 topLeftPos,
            Vector2 size,
            float fontSize,
            Color color,
            bool bold)
        {
            GameObject viewportObj = CreateUIObject(name + "_Viewport", parent);
            RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
            SetTopLeftRect(viewportRect, topLeftPos, size);

            // Masked horizontal viewport (100% transparent-backed, no dark box overlays over the glow)
            RectMask2D rectMask = viewportObj.AddComponent<RectMask2D>();
            rectMask.softness = new Vector2Int(14, 0);

            string formatted = bold ? $"<b>{initialText}</b>" : initialText;
            TextMeshProUGUI tmp = CreateTMPText(
                name + "_Text",
                viewportObj.transform,
                formatted,
                fontSize,
                color,
                TextAlignmentOptions.Center,
                enableAutoSize: false,
                useMonospaceFont: false);

            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;

            RectTransform textRect = tmp.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = Vector2.zero;
            textRect.sizeDelta = size;

            MarqueeText marquee = viewportObj.AddComponent<MarqueeText>();
            marquee.ViewportRect = viewportRect;
            marquee.TextRect = textRect;
            marquee.TextComponent = tmp;
            marquee.LeftEdgeFadeImage = null;
            marquee.RightEdgeFadeImage = null;
            marquee.SetText(initialText);

            return marquee;
        }

        // =====================================================================
        // Screen 3: Room Info (Room Code + Gamemode Badge, Dynamic 20-Slot Grid, Leave Room + Save Room Info)
        // =====================================================================
        private void BuildScreen2RoomInfo(Transform pageRoot)
        {
            GameObject headerPillObj = CreateUIObject("RoomCodeHeaderPill", pageRoot);
            RectTransform headerPillRect = headerPillObj.GetComponent<RectTransform>();
            SetTopLeftRect(headerPillRect, new Vector2((PanelWidth - 320f) * 0.5f, -76f), new Vector2(320f, 30f));

            _roomCodePillBgImage = headerPillObj.AddComponent<Image>();
            ConfigureSlicedImage(_roomCodePillBgImage, _roundedPillFillSprite, _activeTheme.CardBg);

            GameObject pillBorderObj = CreateUIObject("Border", headerPillObj.transform);
            StretchFull(pillBorderObj.GetComponent<RectTransform>());
            _roomCodePillBorderImage = pillBorderObj.AddComponent<Image>();
            ConfigureSlicedImage(_roomCodePillBorderImage, _roundedPillBorderSprite, _activeTheme.CardBorder);
            _roomCodePillBorderImage.raycastTarget = false;

            _roomHeaderCodeText = CreateTMPText(
                "RoomCodeLabel",
                headerPillObj.transform,
                "ROOM : CODE [PUBLIC]",
                15f,
                PrimaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 11f,
                maxFontSize: 15f);
            RectTransform codeRect = _roomHeaderCodeText.GetComponent<RectTransform>();
            codeRect.anchorMin = Vector2.zero;
            codeRect.anchorMax = Vector2.one;
            codeRect.offsetMin = new Vector2(10f, 2f);
            codeRect.offsetMax = new Vector2(-10f, -2f);

            _roomGameModeSubText = CreateTMPText(
                "RoomGameModeSubLabel",
                pageRoot,
                "INFECTION",
                12f,
                _activeTheme.AccentIcon,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 10f,
                maxFontSize: 12f);
            _roomGameModeSubText.characterSpacing = 2.4f;
            SetTopLeftRect(_roomGameModeSubText.GetComponent<RectTransform>(), new Vector2((PanelWidth - 320f) * 0.5f, -109f), new Vector2(320f, 18f));

            for (int i = 0; i < 20; i++)
            {
                int slotIndex = i;
                MenuButton btn = CreateStyledButton(
                    pageRoot,
                    $"PlrSlot_{i + 1}",
                    "Plr",
                    MenuIconType.PlayerAvatar,
                    MenuButtonStyle.PillButton,
                    new Vector2(22f, -128f),
                    new Vector2(258f, 34f),
                    fontSize: 16f,
                    iconSize: 15.5f,
                    onClick: () =>
                    {
                        Player targetPlr = _playerSlots[slotIndex].AssignedPlayer;
                        if (targetPlr != null)
                        {
                            OpenPlayerCheckerForPlayer(targetPlr);
                        }
                    });

                TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
                _playerSlots[i] = new PlayerSlotUI
                {
                    RootObject = btn.gameObject,
                    Rect = btn.GetComponent<RectTransform>(),
                    NameLabel = label,
                    Button = btn,
                    AssignedPlayer = null
                };
                btn.gameObject.SetActive(false);
            }

            // 2-Page Pagination Row (<  1 / 2  >) shown automatically when room has >10 players
            float pagY = -332f;
            MenuButton prevPageBtn = CreateStyledButton(
                pageRoot,
                "Btn_RoomPrevPage",
                "<",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2((PanelWidth - 150f) * 0.5f, pagY),
                new Vector2(44f, 28f),
                fontSize: 16f,
                iconSize: 0f,
                onClick: () =>
                {
                    _roomInfoPageIndex = 0;
                    RefreshRoomInfoScreen();
                },
                centerAlignText: true);
            _roomPrevPageBtnObj = prevPageBtn.gameObject;

            _roomPageIndicatorTmp = CreateTMPText(
                "RoomPageIndicator",
                pageRoot,
                "1 / 2",
                14f,
                SecondaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 11f,
                maxFontSize: 14f,
                useMonospaceFont: true);
            SetTopLeftRect(_roomPageIndicatorTmp.GetComponent<RectTransform>(), new Vector2((PanelWidth - 62f) * 0.5f, pagY), new Vector2(62f, 28f));

            MenuButton nextPageBtn = CreateStyledButton(
                pageRoot,
                "Btn_RoomNextPage",
                ">",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2((PanelWidth + 62f) * 0.5f, pagY),
                new Vector2(44f, 28f),
                fontSize: 16f,
                iconSize: 0f,
                onClick: () =>
                {
                    _roomInfoPageIndex = 1;
                    RefreshRoomInfoScreen();
                },
                centerAlignText: true);
            _roomNextPageBtnObj = nextPageBtn.gameObject;

            // Symmetrical 3-button bottom action bar: Mute All | Leave Room | Save Room Info
            float actionStartX = 20f;
            float fullActionW = PanelWidth - actionStartX * 2f; // 536px
            float actionGap = 10f;
            float actionW = (fullActionW - actionGap * 2f) / 3f; // 172px

            _roomMuteAllButton = CreateStyledButton(
                pageRoot,
                "Btn_RoomMuteAll",
                "Mute All",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(actionStartX, -368f),
                new Vector2(actionW, 38f),
                fontSize: 15f,
                iconSize: 0f,
                onClick: OnMuteAllRoomPressed,
                centerAlignText: true);
            _roomMuteAllButtonLabel = _roomMuteAllButton.GetComponentInChildren<TextMeshProUGUI>();

            CreateStyledButton(
                pageRoot,
                "Btn_LeaveRoom",
                "Leave Room",
                MenuIconType.LeaveDoor,
                MenuButtonStyle.DangerLeave,
                new Vector2(actionStartX + actionW + actionGap, -368f),
                new Vector2(actionW, 38f),
                fontSize: 15f,
                iconSize: 15f,
                onClick: () =>
                {
                    RoomInfoExporter.LeaveCurrentRoom();
                    RefreshRoomInfoScreen();
                },
                centerAlignText: true);

            _saveRoomInfoButton = CreateStyledButton(
                pageRoot,
                "Btn_SaveRoomInfo",
                "Save Room Info",
                MenuIconType.SaveDisk,
                MenuButtonStyle.PillButton,
                new Vector2(actionStartX + (actionW + actionGap) * 2f, -368f),
                new Vector2(actionW, 38f),
                fontSize: 14.5f,
                iconSize: 15f,
                onClick: OnSaveRoomInfoPressed,
                centerAlignText: true);

            _saveRoomInfoButtonLabel = _saveRoomInfoButton.GetComponentInChildren<TextMeshProUGUI>();
        }

        // =====================================================================
        // Screen 3: Client-Side Map Settings (Leaves, Time of Day, Weather)
        // =====================================================================
        private void BuildScreen3MapSettings(Transform pageRoot)
        {
            float leftX = 20f;
            float fullW = PanelWidth - 40f; // 536px

            TextMeshProUGUI subtitleTmp = CreateTMPText(
                "MapSettingsSubtitle",
                pageRoot,
                "CLIENT-SIDE MAP VISUALS",
                12f,
                SecondaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 10f,
                maxFontSize: 12f);
            subtitleTmp.characterSpacing = 1.6f;
            SetTopLeftRect(subtitleTmp.GetComponent<RectTransform>(), new Vector2(24f, -88f), new Vector2(PanelWidth - 48f, 18f));

            MenuButton leavesBtn = CreateStyledButton(
                pageRoot,
                "Btn_MapLeaves",
                "Leaves : ON",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -124f),
                new Vector2(fullW, 54f),
                fontSize: 17f,
                iconSize: 0f,
                onClick: () =>
                {
                    MapSettingsManager.Instance?.ToggleLeaves();
                    RefreshMapSettingsUIState();
                },
                centerAlignText: true);
            _mapLeavesLabel = leavesBtn.GetComponentInChildren<TextMeshProUGUI>();

            MenuButton timeBtn = CreateStyledButton(
                pageRoot,
                "Btn_MapTimeOfDay",
                "Time of Day : Default",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -194f),
                new Vector2(fullW, 54f),
                fontSize: 17f,
                iconSize: 0f,
                onClick: () =>
                {
                    MapSettingsManager.Instance?.CycleTimeOfDay();
                    RefreshMapSettingsUIState();
                },
                centerAlignText: true);
            _mapTimeOfDayLabel = timeBtn.GetComponentInChildren<TextMeshProUGUI>();

            MenuButton weatherBtn = CreateStyledButton(
                pageRoot,
                "Btn_MapWeather",
                "Weather : Clear",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -264f),
                new Vector2(fullW, 54f),
                fontSize: 17f,
                iconSize: 0f,
                onClick: () =>
                {
                    MapSettingsManager.Instance?.CycleWeather();
                    RefreshMapSettingsUIState();
                },
                centerAlignText: true);
            _mapWeatherLabel = weatherBtn.GetComponentInChildren<TextMeshProUGUI>();

            RefreshMapSettingsUIState();
        }

        private void RefreshMapSettingsUIState()
        {
            if (_mapLeavesLabel != null)
            {
                bool leavesAvailable = MapSettingsManager.Instance != null && MapSettingsManager.Instance.AreLeavesAvailable;
                if (!leavesAvailable)
                {
                    _mapLeavesLabel.text = $"Leaves : <color={_activeTheme.SecondaryHex}>Unavailable</color>";
                }
                else
                {
                    _mapLeavesLabel.text = ConfigManager.MapLeavesEnabled
                        ? $"Leaves : <color={_activeTheme.PrimaryHex}>ON</color>"
                        : $"Leaves : <color={_activeTheme.SecondaryHex}>OFF</color>";
                }
            }

            if (_mapTimeOfDayLabel != null)
            {
                string todLabel = ConfigManager.GetMapTimeOfDayLabel();
                string hex = ConfigManager.MapTimeOfDay == MapTimeOfDayPreset.Default
                    ? _activeTheme.SecondaryHex
                    : _activeTheme.PrimaryHex;
                _mapTimeOfDayLabel.text = $"Time of Day : <color={hex}>{todLabel}</color>";
            }

            if (_mapWeatherLabel != null)
            {
                string weatherLabel = ConfigManager.GetMapWeatherLabel();
                string hex = ConfigManager.MapWeather == MapWeatherPreset.Clear
                    ? _activeTheme.SecondaryHex
                    : _activeTheme.PrimaryHex;
                _mapWeatherLabel.text = $"Weather : <color={hex}>{weatherLabel}</color>";
            }
        }

        // =====================================================================
        // Screen 4: Player Checker Info Panel (Pronouns + Advanced Info + Locate + Add Friend)
        // =====================================================================
        private void BuildScreen4PlayerChecker(Transform pageRoot)
        {
            float leftMargin = 26f;
            float leftColumnMaxWidth = 352f;

            _checkerNameText = CreateTMPText(
                "Checker_Name",
                pageRoot,
                "Name : Player1",
                19f,
                PrimaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 13f,
                maxFontSize: 19f);
            _checkerNameText.textWrappingMode = TextWrappingModes.NoWrap;
            _checkerNameText.overflowMode = TextOverflowModes.Ellipsis;
            SetTopLeftRect(_checkerNameText.GetComponent<RectTransform>(), new Vector2(leftMargin, -90f), new Vector2(leftColumnMaxWidth, 30f));

            _checkerUserIdText = CreateTMPText(
                "Checker_UserID",
                pageRoot,
                "UserID : 1234567890ABCD",
                17f,
                PrimaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 11f,
                maxFontSize: 17f);
            _checkerUserIdText.textWrappingMode = TextWrappingModes.NoWrap;
            _checkerUserIdText.overflowMode = TextOverflowModes.Ellipsis;
            SetTopLeftRect(_checkerUserIdText.GetComponent<RectTransform>(), new Vector2(leftMargin, -128f), new Vector2(leftColumnMaxWidth, 30f));

            _checkerCreatedDateText = CreateTMPText(
                "Checker_CreatedDate",
                pageRoot,
                "Created : Loading...",
                17f,
                PrimaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 11.5f,
                maxFontSize: 17f);
            _checkerCreatedDateText.textWrappingMode = TextWrappingModes.NoWrap;
            _checkerCreatedDateText.overflowMode = TextOverflowModes.Ellipsis;
            SetTopLeftRect(_checkerCreatedDateText.GetComponent<RectTransform>(), new Vector2(leftMargin, -166f), new Vector2(leftColumnMaxWidth, 30f));

            _checkerColorCodeText = CreateTMPText(
                "Checker_ColorCode",
                pageRoot,
                "Color Code : 3, 8, 1",
                18.5f,
                PrimaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 13f,
                maxFontSize: 18.5f);
            _checkerColorCodeText.textWrappingMode = TextWrappingModes.NoWrap;
            _checkerColorCodeText.overflowMode = TextOverflowModes.Ellipsis;
            SetTopLeftRect(_checkerColorCodeText.GetComponent<RectTransform>(), new Vector2(leftMargin, -204f), new Vector2(leftColumnMaxWidth, 30f));

            _checkerPronounsText = CreateTMPText(
                "Checker_Pronouns",
                pageRoot,
                "Pronouns : NONE",
                17f,
                PrimaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 12f,
                maxFontSize: 17f);
            _checkerPronounsText.textWrappingMode = TextWrappingModes.NoWrap;
            _checkerPronounsText.overflowMode = TextOverflowModes.Ellipsis;
            SetTopLeftRect(_checkerPronounsText.GetComponent<RectTransform>(), new Vector2(leftMargin, -242f), new Vector2(leftColumnMaxWidth, 30f));
            _checkerPronounsText.gameObject.SetActive(false);

            _checkerBadgesText = CreateTMPText(
                "Checker_Badges",
                pageRoot,
                "CC Badges : NONE",
                17f,
                PrimaryTextColor,
                TextAlignmentOptions.TopLeft,
                enableAutoSize: true,
                minFontSize: 12f,
                maxFontSize: 17f);
            _checkerBadgesText.textWrappingMode = TextWrappingModes.Normal;
            _checkerBadgesText.overflowMode = TextOverflowModes.Ellipsis;
            SetTopLeftRect(_checkerBadgesText.GetComponent<RectTransform>(), new Vector2(leftMargin, -242f), new Vector2(leftColumnMaxWidth, 82f));

            // Right-Side Fur Color Preview Square + 3 Stacked Action Buttons Underneath
            float rightBoxW = 160f;
            float rightBoxX = PanelWidth - rightBoxW - 24f;

            GameObject previewContainer = CreateUIObject("ColorPreviewBox", pageRoot);
            RectTransform previewRect = previewContainer.GetComponent<RectTransform>();
            SetTopLeftRect(previewRect, new Vector2(rightBoxX, -92f), new Vector2(rightBoxW, 144f));

            _checkerColorPreviewBox = previewContainer.AddComponent<Image>();
            ConfigureSlicedImage(_checkerColorPreviewBox, _roundedCardFillSprite, new Color(0.28f, 0.85f, 0.14f, 1f));

            GameObject previewBorderObj = CreateUIObject("ColorPreviewBorder", previewContainer.transform);
            StretchFull(previewBorderObj.GetComponent<RectTransform>());
            _checkerColorPreviewGlow = previewBorderObj.AddComponent<Image>();
            ConfigureSlicedImage(_checkerColorPreviewGlow, _roundedCardBorderSprite, _activeTheme.CardBorder);
            _checkerColorPreviewGlow.raycastTarget = false;

            // 1. Advanced Info Button
            CreateStyledButton(
                pageRoot,
                "Btn_AdvancedPlayerInfo",
                "Advanced Info",
                MenuIconType.ChevronRight,
                MenuButtonStyle.PillButton,
                new Vector2(rightBoxX, -248f),
                new Vector2(rightBoxW, 34f),
                fontSize: 14.5f,
                iconSize: 13f,
                onClick: () => SwitchToPage(MenuPage.PlayerAdvancedInfo),
                centerAlignText: false);

            // 2. Locate / Track Toggle Button
            MenuButton locateBtn = CreateStyledButton(
                pageRoot,
                "Btn_LocateTrack",
                "Locate / Track : OFF",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(rightBoxX, -290f),
                new Vector2(rightBoxW, 34f),
                fontSize: 13.5f,
                iconSize: 0f,
                onClick: ToggleLocateTrackCurrentPlayer,
                centerAlignText: true);
            _locateTrackButtonLabel = locateBtn.GetComponentInChildren<TextMeshProUGUI>();

            // 3. Add Friend Button
            _addFriendButton = CreateStyledButton(
                pageRoot,
                "Btn_AddFriend",
                "Add Friend",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(rightBoxX, -332f),
                new Vector2(rightBoxW, 34f),
                fontSize: 13.5f,
                iconSize: 0f,
                onClick: OnAddFriendButtonPressed,
                centerAlignText: true);
            _addFriendButtonLabel = _addFriendButton.GetComponentInChildren<TextMeshProUGUI>();
        }

        // =====================================================================
        // Screen 7: Player Advanced Info (CC Badges, 12-Category Accessories Grid, Save Player Info)
        // =====================================================================
        private void BuildScreenPlayerAdvancedInfo(Transform pageRoot)
        {
            float leftX = 20f;
            float fullW = PanelWidth - leftX * 2f; // 536px

            // Row 1: CC Badges Bar
            GameObject badgesRow = CreateAdvancedInfoCard(pageRoot, "Adv_CCBadgesRow", new Vector2(leftX, -88f), new Vector2(fullW, 44f));
            _advBadgesText = CreateTMPText(
                "Adv_CCBadgesText",
                badgesRow.transform,
                "CC Badges : NONE",
                16.5f,
                PrimaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 12f,
                maxFontSize: 16.5f);
            _advBadgesText.textWrappingMode = TextWrappingModes.NoWrap;
            _advBadgesText.overflowMode = TextOverflowModes.Ellipsis;
            SetTopLeftRect(_advBadgesText.GetComponent<RectTransform>(), new Vector2(14f, -6f), new Vector2(fullW - 28f, 32f));

            // Row 2: Accessories Count Table (Header + 2x6 grid)
            const float tableH = 186f;
            GameObject accCard = CreateAdvancedInfoCard(pageRoot, "Adv_AccessoriesSection", new Vector2(leftX, -144f), new Vector2(fullW, tableH));

            TextMeshProUGUI accHeader = CreateTMPText(
                "Adv_AccessoriesHeader",
                accCard.transform,
                "Accessories",
                16.5f,
                PrimaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: false,
                useMonospaceFont: false);
            SetTopLeftRect(accHeader.GetComponent<RectTransform>(), new Vector2(14f, -4f), new Vector2(fullW - 28f, 28f));

            CreateTableDividerLine(accCard.transform, "Acc_HeaderDivider", new Vector2(1f, -34f), new Vector2(fullW - 2f, 1f));

            // 2-row x 6-column symmetrical grid matching Gorilla Tag's 12 wardrobe categories
            string[] categories = new[]
            {
                "Tag", "Hat", "Shirt", "Badge", "Arms", "Paw",
                "Hoverboard", "Face", "Pants", "Chest", "Back", "Fur"
            };
            float gridTopY = -35f;
            float gridH = tableH - 35f; // 151px
            float cellW = fullW / 6f;    // ~89.33px
            float cellH = gridH * 0.5f;  // 75.5px

            CreateTableDividerLine(accCard.transform, "Acc_MidRowDivider", new Vector2(1f, gridTopY - cellH), new Vector2(fullW - 2f, 1f));

            for (int col = 1; col < 6; col++)
            {
                CreateTableDividerLine(accCard.transform, $"Acc_ColDivider_{col}", new Vector2(col * cellW, gridTopY), new Vector2(1f, gridH - 1f));
            }

            for (int i = 0; i < categories.Length; i++)
            {
                int row = i / 6;
                int col = i % 6;
                string cat = categories[i];

                float cellX = col * cellW;
                float cellY = gridTopY - row * cellH;

                TextMeshProUGUI catTmp = CreateTMPText(
                    $"Acc_Label_{cat}",
                    accCard.transform,
                    cat,
                    13.5f,
                    SecondaryTextColor,
                    TextAlignmentOptions.Center,
                    enableAutoSize: true,
                    minFontSize: 8.5f,
                    maxFontSize: 13.5f);
                catTmp.textWrappingMode = TextWrappingModes.NoWrap;
                catTmp.overflowMode = TextOverflowModes.Ellipsis;
                SetTopLeftRect(catTmp.GetComponent<RectTransform>(), new Vector2(cellX + 4f, cellY - 10f), new Vector2(cellW - 8f, 22f));

                TextMeshProUGUI countTmp = CreateTMPText(
                    $"Acc_Count_{cat}",
                    accCard.transform,
                    "0",
                    20f,
                    PrimaryTextColor,
                    TextAlignmentOptions.Center,
                    enableAutoSize: true,
                    minFontSize: 12f,
                    maxFontSize: 20f,
                    useMonospaceFont: true);
                SetTopLeftRect(countTmp.GetComponent<RectTransform>(), new Vector2(cellX + 4f, cellY - 36f), new Vector2(cellW - 8f, 30f));

                _advAccessoryCountTexts[cat] = countTmp;
            }

            // Bottom Row: Full-Width Save Player Info Button
            _savePlayerInfoButton = CreateStyledButton(
                pageRoot,
                "Btn_SavePlayerInfo",
                "Save Player Info",
                MenuIconType.SaveDisk,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -348f),
                new Vector2(fullW, 44f),
                fontSize: 16.5f,
                iconSize: 16f,
                onClick: OnSavePlayerInfoPressed,
                centerAlignText: true);
            _savePlayerInfoButtonLabel = _savePlayerInfoButton.GetComponentInChildren<TextMeshProUGUI>();
        }

        private GameObject CreateAdvancedInfoCard(Transform parent, string name, Vector2 topLeft, Vector2 size)
        {
            GameObject cardObj = CreateUIObject(name, parent);
            SetTopLeftRect(cardObj.GetComponent<RectTransform>(), topLeft, size);

            Image bg = cardObj.AddComponent<Image>();
            ConfigureSlicedImage(bg, _roundedCardFillSprite, _activeTheme.CardBg);
            bg.raycastTarget = false;
            _advValueCardBgs.Add(bg);

            GameObject borderObj = CreateUIObject("Border", cardObj.transform);
            StretchFull(borderObj.GetComponent<RectTransform>());
            Image border = borderObj.AddComponent<Image>();
            ConfigureSlicedImage(border, _roundedCardBorderSprite, _activeTheme.CardBorder);
            border.raycastTarget = false;
            _advValueCardBorders.Add(border);

            return cardObj;
        }

        private void CreateTableDividerLine(Transform parent, string name, Vector2 topLeft, Vector2 size)
        {
            GameObject lineObj = CreateUIObject(name, parent);
            SetTopLeftRect(lineObj.GetComponent<RectTransform>(), topLeft, size);
            Image lineImg = lineObj.AddComponent<Image>();
            lineImg.color = _activeTheme.Divider;
            lineImg.raycastTarget = false;
            _advTableDividers.Add(lineImg);
        }

        private void RefreshPlayerAdvancedInfoScreen()
        {
            PlayerCheckerData data = _currentInspectedPlayer ?? RoomInfoExporter.InspectPlayer(PhotonNetwork.LocalPlayer);

            if (_advBadgesText != null)
            {
                string advBadges = RoomInfoExporter.FormatAdvancedBadges(data);
                _advBadgesText.text = $"CC Badges : <color={_activeTheme.PrimaryHex}>{advBadges}</color>";
            }

            Dictionary<string, int> counts = RoomInfoExporter.GetAccessoryCategoryCounts(data);
            foreach (KeyValuePair<string, TextMeshProUGUI> kvp in _advAccessoryCountTexts)
            {
                if (kvp.Value == null) continue;
                int val = counts.TryGetValue(kvp.Key, out int c) ? c : 0;
                kvp.Value.text = val.ToString();
            }
        }

        // =====================================================================
        // Screen 5: Tabbed Settings (General | Visuals | Controls | Pronouns)
        // =====================================================================
        private void BuildScreen5Settings(Transform pageRoot)
        {
            float leftX = 20f;
            float fullW = PanelWidth - 40f; // 536px

            // --- Horizontal Tab Bar (4 clean tabs) ---
            string[] tabTitles = { "General", "Visuals", "Controls", "Pronouns" };
            float tabGap = 8f;
            float tabW = (fullW - tabGap * (tabTitles.Length - 1)) / tabTitles.Length; // 128px
            float tabY = -78f;
            float tabH = 34f;

            for (int i = 0; i < tabTitles.Length; i++)
            {
                SettingsTab tabEnum = (SettingsTab)i;
                float tx = leftX + i * (tabW + tabGap);

                MenuButton tabBtn = CreateStyledButton(
                    pageRoot,
                    $"Btn_SettingsTab_{tabTitles[i]}",
                    tabTitles[i],
                    MenuIconType.None,
                    MenuButtonStyle.PillButton,
                    new Vector2(tx, tabY),
                    new Vector2(tabW, tabH),
                    fontSize: 13.5f,
                    iconSize: 0f,
                    onClick: () => SetActiveSettingsTab(tabEnum),
                    centerAlignText: true);

                _settingsTabButtons[i] = tabBtn;
                _settingsTabLabels[i] = tabBtn.GetComponentInChildren<TextMeshProUGUI>();

                GameObject tabRoot = CreateUIObject($"SettingsTabRoot_{tabTitles[i]}", pageRoot);
                StretchFull(tabRoot.GetComponent<RectTransform>());
                _settingsTabRoots[i] = tabRoot;
            }

            // --- TAB 0: General (Wide comfortable buttons) ---
            Transform generalRoot = _settingsTabRoots[0].transform;
            MenuButton sfxBtn = CreateStyledButton(
                generalRoot,
                "Btn_ToggleSFX",
                "Sound Effects : ON",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -132f),
                new Vector2(fullW, 50f),
                fontSize: 16.5f,
                iconSize: 0f,
                onClick: ToggleSoundEffects,
                centerAlignText: true);
            _settingsSfxToggleLabel = sfxBtn.GetComponentInChildren<TextMeshProUGUI>();

            MenuButton clockFmtBtn = CreateStyledButton(
                generalRoot,
                "Btn_ToggleClockFormat",
                "Clock Format : 24H",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -194f),
                new Vector2(fullW, 50f),
                fontSize: 16.5f,
                iconSize: 0f,
                onClick: ToggleClockFormat,
                centerAlignText: true);
            _settingsClockFormatLabel = clockFmtBtn.GetComponentInChildren<TextMeshProUGUI>();

            MenuButton friendColorBtn = CreateStyledButton(
                generalRoot,
                "Btn_ToggleFriendNameColorSettings",
                "Friend Name Color : ON",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -256f),
                new Vector2(fullW, 50f),
                fontSize: 16.5f,
                iconSize: 0f,
                onClick: ToggleFriendNameColor,
                centerAlignText: true);
            _settingsFriendColorLabel = friendColorBtn.GetComponentInChildren<TextMeshProUGUI>();

            // --- TAB 1: Visuals (6 Clean Themes + RGB Name + Menu Scale) ---
            Transform visualsRoot = _settingsTabRoots[1].transform;
            TextMeshProUGUI themeHeader = CreateTMPText(
                "Settings_ThemeHeader",
                visualsRoot,
                "THEME",
                11.5f,
                SecondaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 9.5f,
                maxFontSize: 11.5f);
            themeHeader.characterSpacing = 1.6f;
            SetTopLeftRect(themeHeader.GetComponent<RectTransform>(), new Vector2(leftX + 4f, -122f), new Vector2(220f, 16f));

            float themeGap = 10f;
            float themeBtnW = (fullW - themeGap * 2f) / 3f; // 172px
            float themeBtnH = 38f;
            float themeRowStepY = 46f;
            float themeStartY = -140f;

            for (int i = 0; i < 6; i++)
            {
                int presetIndex = i;
                int row = i / 3;
                int col = i % 3;
                float x = leftX + col * (themeBtnW + themeGap);
                float y = themeStartY - row * themeRowStepY;

                MenuButton btn = CreateStyledButton(
                    visualsRoot,
                    $"Btn_Theme_{presetIndex}",
                    ThemePresets[presetIndex].Name,
                    MenuIconType.None,
                    MenuButtonStyle.PillButton,
                    new Vector2(x, y),
                    new Vector2(themeBtnW, themeBtnH),
                    fontSize: 13.5f,
                    iconSize: 0f,
                    onClick: () => ApplyTheme(presetIndex, saveToDisk: true),
                    centerAlignText: true);

                _themeOptionButtons[presetIndex] = btn;
                _themeOptionLabels[presetIndex] = btn.GetComponentInChildren<TextMeshProUGUI>();
            }

            MenuButton rgbBtn = CreateStyledButton(
                visualsRoot,
                "Btn_ToggleRgbName",
                "RGB Menu Name : OFF",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -238f),
                new Vector2(fullW, 40f),
                fontSize: 15.5f,
                iconSize: 0f,
                onClick: ToggleRgbMenuName,
                centerAlignText: true);
            _settingsRgbToggleLabel = rgbBtn.GetComponentInChildren<TextMeshProUGUI>();

            TextMeshProUGUI scaleHeader = CreateTMPText(
                "Settings_ScaleHeader",
                visualsRoot,
                "MENU SCALE (0.8X – 1.4X)",
                11.5f,
                SecondaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 9.5f,
                maxFontSize: 11.5f);
            scaleHeader.characterSpacing = 1.6f;
            SetTopLeftRect(scaleHeader.GetComponent<RectTransform>(), new Vector2(leftX + 4f, -292f), new Vector2(420f, 16f));

            float scaleRowY = -312f;
            float scaleRowH = 42f;

            CreateStyledButton(
                visualsRoot,
                "Btn_ScaleMinus",
                "-",
                MenuIconType.None,
                MenuButtonStyle.PrimaryCard,
                new Vector2(leftX, scaleRowY),
                new Vector2(88f, scaleRowH),
                fontSize: 22f,
                iconSize: 0f,
                onClick: () => AdjustMenuScale(-ConfigManager.ScaleStep),
                centerAlignText: true);

            GameObject scaleDisplayCard = CreateUIObject("ScaleValueCard", visualsRoot);
            SetTopLeftRect(scaleDisplayCard.GetComponent<RectTransform>(), new Vector2(leftX + 98f, scaleRowY), new Vector2(206f, scaleRowH));
            _settingsScaleCardBgImage = scaleDisplayCard.AddComponent<Image>();
            ConfigureSlicedImage(_settingsScaleCardBgImage, _roundedCardFillSprite, _activeTheme.CardBg);

            GameObject scaleCardBorderObj = CreateUIObject("Border", scaleDisplayCard.transform);
            StretchFull(scaleCardBorderObj.GetComponent<RectTransform>());
            _settingsScaleCardBorderImage = scaleCardBorderObj.AddComponent<Image>();
            ConfigureSlicedImage(_settingsScaleCardBorderImage, _roundedCardBorderSprite, _activeTheme.CardBorder);
            _settingsScaleCardBorderImage.raycastTarget = false;

            _settingsScaleValueLabel = CreateTMPText(
                "ScaleValueText",
                scaleDisplayCard.transform,
                "1.0x",
                18f,
                PrimaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 13f,
                maxFontSize: 18f,
                useMonospaceFont: true);
            StretchFull(_settingsScaleValueLabel.GetComponent<RectTransform>());

            CreateStyledButton(
                visualsRoot,
                "Btn_ScalePlus",
                "+",
                MenuIconType.None,
                MenuButtonStyle.PrimaryCard,
                new Vector2(leftX + 314f, scaleRowY),
                new Vector2(88f, scaleRowH),
                fontSize: 22f,
                iconSize: 0f,
                onClick: () => AdjustMenuScale(ConfigManager.ScaleStep),
                centerAlignText: true);

            CreateStyledButton(
                visualsRoot,
                "Btn_ScaleReset",
                "Reset 1.0x",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX + 412f, scaleRowY),
                new Vector2(124f, scaleRowH),
                fontSize: 14f,
                iconSize: 0f,
                onClick: ResetMenuScale,
                centerAlignText: true);

            // --- TAB 2: Controls (Menu Trigger + Wrist Pose & Smoothing) ---
            Transform controlsRoot = _settingsTabRoots[2].transform;
            MenuButton triggerBtn = CreateStyledButton(
                controlsRoot,
                "Btn_CycleMenuTrigger",
                "Menu Trigger : 3x Tap",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -136f),
                new Vector2(fullW, 52f),
                fontSize: 16.5f,
                iconSize: 0f,
                onClick: CycleMenuTriggerMode,
                centerAlignText: true);
            _settingsMenuTriggerLabel = triggerBtn.GetComponentInChildren<TextMeshProUGUI>();

            CreateStyledButton(
                controlsRoot,
                "Btn_AdvancedSettings",
                "Wrist Position & Smoothing",
                MenuIconType.SettingsGear,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -202f),
                new Vector2(fullW, 52f),
                fontSize: 16f,
                iconSize: 17f,
                onClick: () => SwitchToPage(MenuPage.AdvancedSettings),
                centerAlignText: true);

            // --- TAB 3: Pronouns (Clean 3x5 Paginated Pronouns Selector) ---
            BuildPronounsTabContent(_settingsTabRoots[3].transform);

            // Centered "by skaifrx" line cleanly above footer
            TextMeshProUGUI authorFooterTmp = CreateTMPText(
                "Settings_AuthorFooter",
                pageRoot,
                "by skaifrx",
                12.5f,
                SecondaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 10f,
                maxFontSize: 12.5f,
                useMonospaceFont: false);
            RectTransform authorFooterRect = authorFooterTmp.GetComponent<RectTransform>();
            authorFooterRect.anchorMin = new Vector2(0.5f, 0f);
            authorFooterRect.anchorMax = new Vector2(0.5f, 0f);
            authorFooterRect.pivot = new Vector2(0.5f, 0f);
            authorFooterRect.anchoredPosition = new Vector2(0f, 38f);
            authorFooterRect.sizeDelta = new Vector2(200f, 16f);

            RefreshSettingsUIState();
        }

        private void BuildPronounsTabContent(Transform tabRoot)
        {
            float leftX = 20f;
            float fullW = PanelWidth - 40f; // 536px

            // Top status pill showing current selection
            GameObject statusPill = CreateUIObject("PronounsStatusPill", tabRoot);
            SetTopLeftRect(statusPill.GetComponent<RectTransform>(), new Vector2(leftX, -120f), new Vector2(fullW, 28f));

            Image pillBg = statusPill.AddComponent<Image>();
            ConfigureSlicedImage(pillBg, _roundedPillFillSprite, _activeTheme.CardBg);
            pillBg.raycastTarget = false;
            _themedCardsBg.Add(pillBg);

            GameObject pillBorderObj = CreateUIObject("Border", statusPill.transform);
            StretchFull(pillBorderObj.GetComponent<RectTransform>());
            Image pillBorder = pillBorderObj.AddComponent<Image>();
            ConfigureSlicedImage(pillBorder, _roundedPillBorderSprite, _activeTheme.CardBorder);
            pillBorder.raycastTarget = false;
            _themedCardsBorder.Add(pillBorder);

            _pronounsCurrentStatusLabel = CreateTMPText(
                "PronounsCurrentStatus",
                statusPill.transform,
                "CURRENT PRONOUNS : NONE",
                13.5f,
                PrimaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 10.5f,
                maxFontSize: 13.5f);
            StretchFull(_pronounsCurrentStatusLabel.GetComponent<RectTransform>());

            // 3 columns x 5 rows = 15 options per page
            const int cols = 3;
            float gap = 10f;
            float colW = (fullW - gap * (cols - 1)) / cols; // ~172px
            float btnH = 38f;
            float rowStep = 43f;
            float startY = -156f;

            for (int i = 0; i < 15; i++)
            {
                int slotIdx = i;
                int row = i / cols;
                int col = i % cols;
                float x = leftX + col * (colW + gap);
                float y = startY - row * rowStep;

                MenuButton btn = CreateStyledButton(
                    tabRoot,
                    $"Btn_PronounSlot_{i}",
                    "NONE",
                    MenuIconType.None,
                    MenuButtonStyle.PillButton,
                    new Vector2(x, y),
                    new Vector2(colW, btnH),
                    fontSize: 13.5f,
                    iconSize: 0f,
                    onClick: () =>
                    {
                        string val = _pronounSlots[slotIdx].PronounValue;
                        if (!string.IsNullOrEmpty(val))
                        {
                            SelectPronoun(val);
                        }
                    },
                    centerAlignText: true);

                _pronounSlots[i] = new PronounSlotUI
                {
                    RootObject = btn.gameObject,
                    Button = btn,
                    Label = btn.GetComponentInChildren<TextMeshProUGUI>(),
                    PronounValue = null
                };
            }

            // Pagination (< 1 / 2 >)
            float pagY = -374f;
            MenuButton prevBtn = CreateStyledButton(
                tabRoot,
                "Btn_PronounsPrev",
                "<",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2((PanelWidth - 150f) * 0.5f, pagY),
                new Vector2(44f, 28f),
                fontSize: 15f,
                iconSize: 0f,
                onClick: () =>
                {
                    _pronounsPageIndex = 0;
                    RefreshPronounsScreen();
                },
                centerAlignText: true);
            _pronounsPrevBtnObj = prevBtn.gameObject;

            _pronounsPageIndicatorTmp = CreateTMPText(
                "PronounsPageIndicator",
                tabRoot,
                "1 / 2",
                13.5f,
                SecondaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 11f,
                maxFontSize: 13.5f,
                useMonospaceFont: true);
            SetTopLeftRect(_pronounsPageIndicatorTmp.GetComponent<RectTransform>(), new Vector2((PanelWidth - 62f) * 0.5f, pagY), new Vector2(62f, 28f));

            MenuButton nextBtn = CreateStyledButton(
                tabRoot,
                "Btn_PronounsNext",
                ">",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2((PanelWidth + 62f) * 0.5f, pagY),
                new Vector2(44f, 28f),
                fontSize: 15f,
                iconSize: 0f,
                onClick: () =>
                {
                    _pronounsPageIndex = 1;
                    RefreshPronounsScreen();
                },
                centerAlignText: true);
            _pronounsNextBtnObj = nextBtn.gameObject;
        }

        // =====================================================================
        // Screen 8: Friends (Incoming / Outgoing Tabs, Friends List, Remove Confirmation)
        // =====================================================================
        private void BuildScreen8Friends(Transform pageRoot)
        {
            float leftX = 20f;
            float fullW = PanelWidth - 40f; // 536px
            float gap = 12f;
            float halfW = (fullW - gap) * 0.5f;

            _friendsMainContentRoot = CreateUIObject("FriendsMainContent", pageRoot);
            StretchFull(_friendsMainContentRoot.GetComponent<RectTransform>());

            // Top 2 Tab/Filter Buttons: Incoming | Outgoing
            _friendsIncomingTabBtn = CreateStyledButton(
                _friendsMainContentRoot.transform,
                "Btn_FriendsTabIncoming",
                "Incoming",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX, -78f),
                new Vector2(halfW, 32f),
                fontSize: 14.5f,
                iconSize: 0f,
                onClick: () =>
                {
                    _activeFriendsTab = FriendsRequestTab.Incoming;
                    _friendsRequestPageIndex = 0;
                    RefreshFriendsScreen();
                },
                centerAlignText: true);
            _friendsIncomingTabLabel = _friendsIncomingTabBtn.GetComponentInChildren<TextMeshProUGUI>();

            _friendsOutgoingTabBtn = CreateStyledButton(
                _friendsMainContentRoot.transform,
                "Btn_FriendsTabOutgoing",
                "Outgoing",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(leftX + halfW + gap, -78f),
                new Vector2(halfW, 32f),
                fontSize: 14.5f,
                iconSize: 0f,
                onClick: () =>
                {
                    _activeFriendsTab = FriendsRequestTab.Outgoing;
                    _friendsRequestPageIndex = 0;
                    RefreshFriendsScreen();
                },
                centerAlignText: true);
            _friendsOutgoingTabLabel = _friendsOutgoingTabBtn.GetComponentInChildren<TextMeshProUGUI>();

            // Requests Container Card (y = -116f, height = 114f)
            GameObject reqCard = CreateUIObject("FriendsRequestsCard", _friendsMainContentRoot.transform);
            SetTopLeftRect(reqCard.GetComponent<RectTransform>(), new Vector2(leftX, -116f), new Vector2(fullW, 114f));
            Image reqBg = reqCard.AddComponent<Image>();
            ConfigureSlicedImage(reqBg, _roundedCardFillSprite, _activeTheme.CardBg);
            reqBg.raycastTarget = false;
            _themedCardsBg.Add(reqBg);

            GameObject reqBorderObj = CreateUIObject("Border", reqCard.transform);
            StretchFull(reqBorderObj.GetComponent<RectTransform>());
            Image reqBorder = reqBorderObj.AddComponent<Image>();
            ConfigureSlicedImage(reqBorder, _roundedCardBorderSprite, _activeTheme.CardBorder);
            reqBorder.raycastTarget = false;
            _themedCardsBorder.Add(reqBorder);

            _friendsRequestsEmptyText = CreateTMPText(
                "FriendsRequestsEmpty",
                reqCard.transform,
                "No incoming requests",
                14.5f,
                SecondaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 11f,
                maxFontSize: 14.5f);
            StretchFull(_friendsRequestsEmptyText.GetComponent<RectTransform>());

            for (int i = 0; i < 2; i++)
            {
                int slotIdx = i;
                float rowY = -8f - i * 40f;
                GameObject rowObj = CreateUIObject($"ReqRow_{i}", reqCard.transform);
                SetTopLeftRect(rowObj.GetComponent<RectTransform>(), new Vector2(10f, rowY), new Vector2(fullW - 20f, 34f));

                TextMeshProUGUI nameTmp = CreateTMPText(
                    "ReqName",
                    rowObj.transform,
                    "Player",
                    15.5f,
                    PrimaryTextColor,
                    TextAlignmentOptions.MidlineLeft,
                    enableAutoSize: true,
                    minFontSize: 11f,
                    maxFontSize: 15.5f);
                nameTmp.textWrappingMode = TextWrappingModes.NoWrap;
                nameTmp.overflowMode = TextOverflowModes.Ellipsis;
                SetTopLeftRect(nameTmp.GetComponent<RectTransform>(), new Vector2(6f, -1f), new Vector2(fullW - 208f, 32f));

                MenuButton acceptBtn = CreateStyledButton(
                    rowObj.transform,
                    $"Btn_ReqAccept_{i}",
                    "Accept",
                    MenuIconType.None,
                    MenuButtonStyle.PillButton,
                    new Vector2(fullW - 196f, -2f),
                    new Vector2(84f, 30f),
                    fontSize: 13f,
                    iconSize: 0f,
                    onClick: () =>
                    {
                        string uid = _friendRequestSlots[slotIdx].TargetUserId;
                        if (!string.IsNullOrEmpty(uid))
                        {
                            FriendsManager.AcceptIncomingRequest(uid);
                        }
                    },
                    centerAlignText: true);

                MenuButton declineBtn = CreateStyledButton(
                    rowObj.transform,
                    $"Btn_ReqDecline_{i}",
                    "Decline",
                    MenuIconType.None,
                    MenuButtonStyle.DangerLeave,
                    new Vector2(fullW - 106f, -2f),
                    new Vector2(84f, 30f),
                    fontSize: 13f,
                    iconSize: 0f,
                    onClick: () =>
                    {
                        string uid = _friendRequestSlots[slotIdx].TargetUserId;
                        if (!string.IsNullOrEmpty(uid))
                        {
                            FriendsManager.DeclineIncomingRequest(uid);
                        }
                    },
                    centerAlignText: true);

                MenuButton cancelBtn = CreateStyledButton(
                    rowObj.transform,
                    $"Btn_ReqCancel_{i}",
                    "Cancel",
                    MenuIconType.None,
                    MenuButtonStyle.DangerLeave,
                    new Vector2(fullW - 116f, -2f),
                    new Vector2(94f, 30f),
                    fontSize: 13f,
                    iconSize: 0f,
                    onClick: () =>
                    {
                        string uid = _friendRequestSlots[slotIdx].TargetUserId;
                        if (!string.IsNullOrEmpty(uid))
                        {
                            FriendsManager.CancelOutgoingRequest(uid);
                        }
                    },
                    centerAlignText: true);

                _friendRequestSlots[i] = new FriendRequestSlotUI
                {
                    RowObject = rowObj,
                    NameLabel = nameTmp,
                    AcceptBtnObj = acceptBtn.gameObject,
                    DeclineBtnObj = declineBtn.gameObject,
                    CancelBtnObj = cancelBtn.gameObject,
                    TargetUserId = null
                };
                rowObj.SetActive(false);
            }

            // Mini Requests Pagination (< 1 / K >)
            float reqPagY = -86f;
            MenuButton reqPrev = CreateStyledButton(
                reqCard.transform, "Btn_ReqPrev", "<", MenuIconType.None, MenuButtonStyle.PillButton,
                new Vector2((fullW - 120f) * 0.5f, reqPagY), new Vector2(34f, 22f), 13f, 0f,
                () => { _friendsRequestPageIndex = Mathf.Max(0, _friendsRequestPageIndex - 1); RefreshFriendsScreen(); }, true);
            _friendsReqPrevBtnObj = reqPrev.gameObject;

            _friendsReqPageIndicator = CreateTMPText("ReqPageInd", reqCard.transform, "1 / 1", 12f, SecondaryTextColor,
                TextAlignmentOptions.Center, true, 10f, 12f, useMonospaceFont: true);
            SetTopLeftRect(_friendsReqPageIndicator.GetComponent<RectTransform>(), new Vector2((fullW - 52f) * 0.5f, reqPagY), new Vector2(52f, 22f));

            MenuButton reqNext = CreateStyledButton(
                reqCard.transform, "Btn_ReqNext", ">", MenuIconType.None, MenuButtonStyle.PillButton,
                new Vector2((fullW + 52f) * 0.5f, reqPagY), new Vector2(34f, 22f), 13f, 0f,
                () => { _friendsRequestPageIndex++; RefreshFriendsScreen(); }, true);
            _friendsReqNextBtnObj = reqNext.gameObject;

            // Accepted Friends Section Label
            _friendsListHeaderTmp = CreateTMPText(
                "FriendsListHeader",
                _friendsMainContentRoot.transform,
                "FRIENDS (0)",
                12f,
                SecondaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 10f,
                maxFontSize: 12f);
            _friendsListHeaderTmp.characterSpacing = 1.6f;
            SetTopLeftRect(_friendsListHeaderTmp.GetComponent<RectTransform>(), new Vector2(leftX + 4f, -238f), new Vector2(320f, 18f));

            _friendsListEmptyText = CreateTMPText(
                "FriendsListEmpty",
                _friendsMainContentRoot.transform,
                "No friends saved yet. Inspect a GorillaPad user in Player Checker to add.",
                14f,
                SecondaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 11f,
                maxFontSize: 14f);
            _friendsListEmptyText.textWrappingMode = TextWrappingModes.Normal;
            SetTopLeftRect(_friendsListEmptyText.GetComponent<RectTransform>(), new Vector2(leftX + 20f, -280f), new Vector2(fullW - 40f, 64f));

            // 2 columns x 3 rows = 6 Friends per page
            float colW = (fullW - 14f) * 0.5f;
            float fStartY = -260f;
            float fBtnH = 36f;
            float fStepY = 42f;

            for (int i = 0; i < 6; i++)
            {
                int slotIdx = i;
                int col = i % 2;
                int row = i / 2;
                float x = leftX + col * (colW + 14f);
                float y = fStartY - row * fStepY;

                MenuButton friendBtn = CreateStyledButton(
                    _friendsMainContentRoot.transform,
                    $"Btn_FriendSlot_{i}",
                    "Friend",
                    MenuIconType.PlayerAvatar,
                    MenuButtonStyle.PillButton,
                    new Vector2(x, y),
                    new Vector2(colW, fBtnH),
                    fontSize: 15f,
                    iconSize: 15f,
                    onClick: () =>
                    {
                        FriendListSlotUI slot = _friendListSlots[slotIdx];
                        if (!string.IsNullOrEmpty(slot.FriendUserId))
                        {
                            OpenRemoveFriendConfirmation(slot.FriendUserId, slot.FriendName);
                        }
                    },
                    centerAlignText: false);

                _friendListSlots[i] = new FriendListSlotUI
                {
                    RootObject = friendBtn.gameObject,
                    Button = friendBtn,
                    NameLabel = friendBtn.GetComponentInChildren<TextMeshProUGUI>(),
                    FriendUserId = null,
                    FriendName = null
                };
                friendBtn.gameObject.SetActive(false);
            }

            // Accepted Friends Pagination (< 1 / M >)
            float fPagY = -390f;
            MenuButton fPrev = CreateStyledButton(
                _friendsMainContentRoot.transform, "Btn_FriendsPrev", "<", MenuIconType.None, MenuButtonStyle.PillButton,
                new Vector2((PanelWidth - 140f) * 0.5f, fPagY), new Vector2(40f, 26f), 15f, 0f,
                () => { _friendsListPageIndex = Mathf.Max(0, _friendsListPageIndex - 1); RefreshFriendsScreen(); }, true);
            _friendsListPrevBtnObj = fPrev.gameObject;

            _friendsListPageIndicator = CreateTMPText("FriendsPageInd", _friendsMainContentRoot.transform, "1 / 1", 13.5f, SecondaryTextColor,
                TextAlignmentOptions.Center, true, 10.5f, 13.5f, useMonospaceFont: true);
            SetTopLeftRect(_friendsListPageIndicator.GetComponent<RectTransform>(), new Vector2((PanelWidth - 58f) * 0.5f, fPagY), new Vector2(58f, 26f));

            MenuButton fNext = CreateStyledButton(
                _friendsMainContentRoot.transform, "Btn_FriendsNext", ">", MenuIconType.None, MenuButtonStyle.PillButton,
                new Vector2((PanelWidth + 58f) * 0.5f, fPagY), new Vector2(40f, 26f), 15f, 0f,
                () => { _friendsListPageIndex++; RefreshFriendsScreen(); }, true);
            _friendsListNextBtnObj = fNext.gameObject;

            // Remove Friend Confirmation Prompt Overlay (Replaces list while active so VR colliders never bleed through)
            _friendsConfirmOverlayRoot = CreateUIObject("FriendsRemoveConfirmOverlay", pageRoot);
            StretchFull(_friendsConfirmOverlayRoot.GetComponent<RectTransform>());

            GameObject confirmCard = CreateUIObject("ConfirmCard", _friendsConfirmOverlayRoot.transform);
            SetTopLeftRect(confirmCard.GetComponent<RectTransform>(), new Vector2((PanelWidth - 360f) * 0.5f, -158f), new Vector2(360f, 158f));
            Image cBg = confirmCard.AddComponent<Image>();
            ConfigureSlicedImage(cBg, _roundedCardFillSprite, _activeTheme.CardBg);
            cBg.raycastTarget = false;
            _themedCardsBg.Add(cBg);

            GameObject cBorderObj = CreateUIObject("Border", confirmCard.transform);
            StretchFull(cBorderObj.GetComponent<RectTransform>());
            Image cBorder = cBorderObj.AddComponent<Image>();
            ConfigureSlicedImage(cBorder, _roundedCardBorderSprite, _activeTheme.CardBorder);
            cBorder.raycastTarget = false;
            _themedCardsBorder.Add(cBorder);

            TextMeshProUGUI confirmTitle = CreateTMPText(
                "ConfirmTitle",
                confirmCard.transform,
                "Remove Friend?",
                20f,
                PrimaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 15f,
                maxFontSize: 20f);
            SetTopLeftRect(confirmTitle.GetComponent<RectTransform>(), new Vector2(20f, -20f), new Vector2(320f, 32f));

            _friendsConfirmNameText = CreateTMPText(
                "ConfirmTargetName",
                confirmCard.transform,
                "Player",
                15.5f,
                SecondaryTextColor,
                TextAlignmentOptions.Center,
                enableAutoSize: true,
                minFontSize: 12f,
                maxFontSize: 15.5f);
            SetTopLeftRect(_friendsConfirmNameText.GetComponent<RectTransform>(), new Vector2(20f, -54f), new Vector2(320f, 26f));

            CreateStyledButton(
                confirmCard.transform,
                "Btn_ConfirmRemoveYes",
                "Yes",
                MenuIconType.None,
                MenuButtonStyle.DangerLeave,
                new Vector2(34f, -96f),
                new Vector2(138f, 38f),
                fontSize: 16f,
                iconSize: 0f,
                onClick: () =>
                {
                    if (!string.IsNullOrEmpty(_pendingRemoveFriendUserId))
                    {
                        FriendsManager.RemoveFriend(_pendingRemoveFriendUserId);
                    }
                    CloseRemoveFriendConfirmation();
                },
                centerAlignText: true);

            CreateStyledButton(
                confirmCard.transform,
                "Btn_ConfirmRemoveNo",
                "No",
                MenuIconType.None,
                MenuButtonStyle.PillButton,
                new Vector2(188f, -96f),
                new Vector2(138f, 38f),
                fontSize: 16f,
                iconSize: 0f,
                onClick: CloseRemoveFriendConfirmation,
                centerAlignText: true);

            _friendsConfirmOverlayRoot.SetActive(false);
        }

        private void OpenRemoveFriendConfirmation(string userId, string friendName)
        {
            MenuButton.NotifyPageOrStateTransition();
            _pendingRemoveFriendUserId = userId;
            if (_friendsConfirmNameText != null)
            {
                _friendsConfirmNameText.text = string.IsNullOrWhiteSpace(friendName) ? userId : friendName;
            }
            if (_friendsMainContentRoot != null) _friendsMainContentRoot.SetActive(false);
            if (_friendsConfirmOverlayRoot != null) _friendsConfirmOverlayRoot.SetActive(true);
        }

        private void CloseRemoveFriendConfirmation()
        {
            MenuButton.NotifyPageOrStateTransition();
            _pendingRemoveFriendUserId = null;
            if (_friendsConfirmOverlayRoot != null) _friendsConfirmOverlayRoot.SetActive(false);
            if (_friendsMainContentRoot != null) _friendsMainContentRoot.SetActive(true);
            RefreshFriendsScreen();
        }

        private void RefreshFriendsScreen()
        {
            List<FriendRequestEntry> incoming = FriendsManager.GetIncomingRequestsSnapshot();
            List<FriendRequestEntry> outgoing = FriendsManager.GetOutgoingRequestsSnapshot();
            List<FriendEntry> friends = FriendsManager.GetFriendsSnapshot();

            bool isIncomingTab = _activeFriendsTab == FriendsRequestTab.Incoming;
            if (_friendsIncomingTabLabel != null)
            {
                _friendsIncomingTabLabel.text = incoming.Count > 0 ? $"Incoming ({incoming.Count})" : "Incoming";
                _friendsIncomingTabLabel.color = isIncomingTab ? _activeTheme.PrimaryText : _activeTheme.SecondaryText;
            }
            if (_friendsOutgoingTabLabel != null)
            {
                _friendsOutgoingTabLabel.text = outgoing.Count > 0 ? $"Outgoing ({outgoing.Count})" : "Outgoing";
                _friendsOutgoingTabLabel.color = !isIncomingTab ? _activeTheme.PrimaryText : _activeTheme.SecondaryText;
            }

            if (_friendsIncomingTabBtn != null)
            {
                _friendsIncomingTabBtn.NormalBgColor = isIncomingTab ? _activeTheme.CardHoverBg : _activeTheme.CardBg;
                _friendsIncomingTabBtn.NormalBorderColor = isIncomingTab ? _activeTheme.CardGlowBorder : _activeTheme.CardBorder;
                _friendsIncomingTabBtn.ApplyVisualState();
            }
            if (_friendsOutgoingTabBtn != null)
            {
                _friendsOutgoingTabBtn.NormalBgColor = !isIncomingTab ? _activeTheme.CardHoverBg : _activeTheme.CardBg;
                _friendsOutgoingTabBtn.NormalBorderColor = !isIncomingTab ? _activeTheme.CardGlowBorder : _activeTheme.CardBorder;
                _friendsOutgoingTabBtn.ApplyVisualState();
            }

            // Requests list (2 per page)
            List<FriendRequestEntry> activeRequests = isIncomingTab ? incoming : outgoing;
            int totalReqPages = Mathf.Max(1, Mathf.CeilToInt(activeRequests.Count / 2f));
            _friendsRequestPageIndex = Mathf.Clamp(_friendsRequestPageIndex, 0, totalReqPages - 1);

            if (_friendsRequestsEmptyText != null)
            {
                _friendsRequestsEmptyText.gameObject.SetActive(activeRequests.Count == 0);
                _friendsRequestsEmptyText.text = isIncomingTab ? "No incoming requests" : "No outgoing requests";
            }

            bool showReqPager = activeRequests.Count > 2;
            if (_friendsReqPrevBtnObj != null) _friendsReqPrevBtnObj.SetActive(showReqPager);
            if (_friendsReqNextBtnObj != null) _friendsReqNextBtnObj.SetActive(showReqPager);
            if (_friendsReqPageIndicator != null)
            {
                _friendsReqPageIndicator.gameObject.SetActive(showReqPager);
                _friendsReqPageIndicator.text = $"{_friendsRequestPageIndex + 1} / {totalReqPages}";
            }

            int reqStart = _friendsRequestPageIndex * 2;
            for (int i = 0; i < _friendRequestSlots.Length; i++)
            {
                FriendRequestSlotUI slot = _friendRequestSlots[i];
                if (slot.RowObject == null) continue;

                int dataIdx = reqStart + i;
                if (dataIdx < activeRequests.Count)
                {
                    FriendRequestEntry req = activeRequests[dataIdx];
                    slot.TargetUserId = req.UserId;
                    _friendRequestSlots[i] = slot;

                    if (slot.NameLabel != null) slot.NameLabel.text = req.Name;
                    if (slot.AcceptBtnObj != null) slot.AcceptBtnObj.SetActive(isIncomingTab);
                    if (slot.DeclineBtnObj != null) slot.DeclineBtnObj.SetActive(isIncomingTab);
                    if (slot.CancelBtnObj != null) slot.CancelBtnObj.SetActive(!isIncomingTab);

                    if (!slot.RowObject.activeSelf) slot.RowObject.SetActive(true);
                }
                else
                {
                    slot.TargetUserId = null;
                    _friendRequestSlots[i] = slot;
                    if (slot.RowObject.activeSelf) slot.RowObject.SetActive(false);
                }
            }

            // Accepted Friends List (6 per page)
            if (_friendsListHeaderTmp != null)
            {
                _friendsListHeaderTmp.text = $"FRIENDS ({friends.Count})";
            }
            if (_friendsListEmptyText != null)
            {
                _friendsListEmptyText.gameObject.SetActive(friends.Count == 0);
            }

            int totalFriendPages = Mathf.Max(1, Mathf.CeilToInt(friends.Count / 6f));
            _friendsListPageIndex = Mathf.Clamp(_friendsListPageIndex, 0, totalFriendPages - 1);

            bool showFriendsPager = friends.Count > 6;
            if (_friendsListPrevBtnObj != null) _friendsListPrevBtnObj.SetActive(showFriendsPager);
            if (_friendsListNextBtnObj != null) _friendsListNextBtnObj.SetActive(showFriendsPager);
            if (_friendsListPageIndicator != null)
            {
                _friendsListPageIndicator.gameObject.SetActive(showFriendsPager);
                _friendsListPageIndicator.text = $"{_friendsListPageIndex + 1} / {totalFriendPages}";
            }

            int friendStart = _friendsListPageIndex * 6;
            for (int i = 0; i < _friendListSlots.Length; i++)
            {
                FriendListSlotUI slot = _friendListSlots[i];
                if (slot.RootObject == null) continue;

                int dataIdx = friendStart + i;
                if (dataIdx < friends.Count)
                {
                    FriendEntry f = friends[dataIdx];
                    Player inRoom = FriendsManager.FindRoomPlayerByUserId(f.UserId);
                    string displayName = (inRoom != null && !string.IsNullOrWhiteSpace(inRoom.NickName))
                        ? RoomInfoExporter.SanitizeText(inRoom.NickName, 16)
                        : RoomInfoExporter.SanitizeText(f.LastKnownName, 16);

                    slot.FriendUserId = f.UserId;
                    slot.FriendName = displayName;
                    _friendListSlots[i] = slot;

                    if (slot.NameLabel != null)
                    {
                        string statusDot = inRoom != null
                            ? $"<color={_activeTheme.SuccessHex}>●</color>"
                            : $"<color={_activeTheme.SecondaryHex}>●</color>";
                        slot.NameLabel.text = $"{statusDot}  {displayName}";
                    }

                    if (!slot.RootObject.activeSelf) slot.RootObject.SetActive(true);
                    slot.Button?.SyncColliderSize();
                }
                else
                {
                    slot.FriendUserId = null;
                    slot.FriendName = null;
                    _friendListSlots[i] = slot;
                    if (slot.RootObject.activeSelf) slot.RootObject.SetActive(false);
                }
            }
        }

        // =====================================================================
        // Screen 9 Helper: Refresh Pronouns Grid (hosted inside Settings -> Pronouns tab)
        // =====================================================================
        private void RefreshPronounsScreen()
        {
            string[] allOptions = ConfigManager.PronounOptions;
            string selected = ConfigManager.NormalizePronounSelection(ConfigManager.SelectedPronouns);

            if (_pronounsCurrentStatusLabel != null)
            {
                _pronounsCurrentStatusLabel.text = selected == "NONE"
                    ? $"CURRENT PRONOUNS : <color={_activeTheme.SecondaryHex}>NONE</color>"
                    : $"CURRENT PRONOUNS : <color={_activeTheme.PrimaryHex}>{selected}</color>";
            }

            int totalPages = Mathf.Max(1, Mathf.CeilToInt(allOptions.Length / 15f));
            _pronounsPageIndex = Mathf.Clamp(_pronounsPageIndex, 0, totalPages - 1);

            if (_pronounsPrevBtnObj != null) _pronounsPrevBtnObj.SetActive(totalPages > 1);
            if (_pronounsNextBtnObj != null) _pronounsNextBtnObj.SetActive(totalPages > 1);
            if (_pronounsPageIndicatorTmp != null)
            {
                _pronounsPageIndicatorTmp.text = $"{_pronounsPageIndex + 1} / {totalPages}";
            }

            int startIdx = _pronounsPageIndex * 15;
            for (int i = 0; i < _pronounSlots.Length; i++)
            {
                PronounSlotUI slot = _pronounSlots[i];
                if (slot.RootObject == null) continue;

                int dataIdx = startIdx + i;
                if (dataIdx < allOptions.Length)
                {
                    string option = allOptions[dataIdx];
                    bool isSelected = string.Equals(option, selected, StringComparison.Ordinal);

                    slot.PronounValue = option;
                    _pronounSlots[i] = slot;

                    if (slot.Button != null)
                    {
                        slot.Button.NormalBgColor = isSelected ? _activeTheme.CardHoverBg : _activeTheme.CardBg;
                        slot.Button.NormalBorderColor = isSelected ? _activeTheme.CardGlowBorder : _activeTheme.CardBorder;
                        slot.Button.ApplyVisualState();
                        slot.Button.SyncColliderSize();
                    }

                    if (slot.Label != null)
                    {
                        slot.Label.text = isSelected ? $"●  {option}" : option;
                        slot.Label.color = isSelected ? _activeTheme.PrimaryText : _activeTheme.SecondaryText;
                    }

                    if (!slot.RootObject.activeSelf) slot.RootObject.SetActive(true);
                }
                else
                {
                    slot.PronounValue = null;
                    _pronounSlots[i] = slot;
                    if (slot.RootObject.activeSelf) slot.RootObject.SetActive(false);
                }
            }
        }

        // =====================================================================
        // 12. Reusable Minimalist UI Widget Builders
        // =====================================================================
        /// <summary>
        /// Builds a Main Menu primary row matching 3556ff20.jpeg: generous rounded corners,
        /// clean left-aligned label, and a minimal thin right chevron ('›') on the right side.
        /// </summary>
        private static void ConfigureSlicedImage(Image img, Sprite sprite, Color color)
        {
            if (img == null) return;
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = HighDpiSliceMultiplier;
            img.color = color;
        }

        // =====================================================================
        // Advanced Settings sub-page (wrist smoothing toggles, pose offsets, reset)
        // =====================================================================
        private void BuildScreenAdvancedSettings(Transform pageRoot)
        {
            float leftX = 24f;
            float fullW = PanelWidth - 48f;
            float gap = 12f;
            float halfW = (fullW - gap) * 0.5f;

            MenuButton smoothPosBtn = CreateStyledButton(
                pageRoot, "Btn_SmoothPosition", "Smooth Position : ON",
                MenuIconType.None, MenuButtonStyle.PillButton,
                new Vector2(leftX, -90f), new Vector2(halfW, 36f),
                fontSize: 15f, iconSize: 0f, onClick: ToggleSmoothPosition, centerAlignText: true);
            _advSmoothPosLabel = smoothPosBtn.GetComponentInChildren<TextMeshProUGUI>();

            MenuButton smoothRotBtn = CreateStyledButton(
                pageRoot, "Btn_SmoothRotation", "Smooth Rotation : ON",
                MenuIconType.None, MenuButtonStyle.PillButton,
                new Vector2(leftX + halfW + gap, -90f), new Vector2(halfW, 36f),
                fontSize: 15f, iconSize: 0f, onClick: ToggleSmoothRotation, centerAlignText: true);
            _advSmoothRotLabel = smoothRotBtn.GetComponentInChildren<TextMeshProUGUI>();

            CreateAdvancedHeader(pageRoot, "MENU POSITION OFFSET (M)", leftX + 4f, -134f);
            float colW = (fullW - gap * 2f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                int axis = i;
                CreateStepperRow(pageRoot, $"Pos{i}", leftX + i * (colW + gap), -154f, colW,
                    dir => StepPosOffset(axis, dir), out _advPosValueLabels[i]);
            }

            CreateAdvancedHeader(pageRoot, "MENU ROTATION OFFSET (DEG)", leftX + 4f, -198f);
            for (int i = 0; i < 3; i++)
            {
                int axis = i;
                CreateStepperRow(pageRoot, $"Rot{i}", leftX + i * (colW + gap), -218f, colW,
                    dir => StepRotOffset(axis, dir), out _advRotValueLabels[i]);
            }

            CreateStyledButton(
                pageRoot, "Btn_ResetOffsets", "Reset Offsets",
                MenuIconType.None, MenuButtonStyle.PillButton,
                new Vector2(leftX, -268f), new Vector2(fullW, 36f),
                fontSize: 15f, iconSize: 0f, onClick: ResetPoseOffsetsAction, centerAlignText: true);

            RefreshAdvancedSettingsUIState();
        }

        private void CreateAdvancedHeader(Transform parent, string text, float x, float y)
        {
            TextMeshProUGUI header = CreateTMPText(
                "Adv_Header_" + text.Substring(0, 8), parent, text, 12f, SecondaryTextColor,
                TextAlignmentOptions.MidlineLeft, enableAutoSize: true, minFontSize: 10f, maxFontSize: 12f);
            header.characterSpacing = 1.6f;
            SetTopLeftRect(header.GetComponent<RectTransform>(), new Vector2(x, y), new Vector2(380f, 18f));
        }

        private void CreateStepperRow(
            Transform parent, string id, float x, float y, float totalW,
            Action<int> onStep, out TextMeshProUGUI valueLabel)
        {
            const float h = 34f;
            const float btnW = 34f;
            const float gap = 2f;
            float cardW = totalW - btnW * 2f - gap * 2f;

            CreateStyledButton(
                parent, $"Btn_Adv_{id}_Minus", "-", MenuIconType.None, MenuButtonStyle.PillButton,
                new Vector2(x, y), new Vector2(btnW, h),
                fontSize: 20f, iconSize: 0f, onClick: () => onStep(-1), centerAlignText: true);

            GameObject card = CreateUIObject($"Adv_{id}_Card", parent);
            SetTopLeftRect(card.GetComponent<RectTransform>(), new Vector2(x + btnW + gap, y), new Vector2(cardW, h));
            Image bg = card.AddComponent<Image>();
            ConfigureSlicedImage(bg, _roundedPillFillSprite, _activeTheme.CardBg);
            bg.raycastTarget = false;
            _advValueCardBgs.Add(bg);

            GameObject borderObj = CreateUIObject("Border", card.transform);
            StretchFull(borderObj.GetComponent<RectTransform>());
            Image border = borderObj.AddComponent<Image>();
            ConfigureSlicedImage(border, _roundedPillBorderSprite, _activeTheme.CardBorder);
            border.raycastTarget = false;
            _advValueCardBorders.Add(border);

            valueLabel = CreateTMPText(
                $"Adv_{id}_Value", card.transform, "X 0.00", 15f, PrimaryTextColor,
                TextAlignmentOptions.Center, enableAutoSize: true, minFontSize: 11f, maxFontSize: 15f,
                useMonospaceFont: true);
            StretchFull(valueLabel.GetComponent<RectTransform>());

            CreateStyledButton(
                parent, $"Btn_Adv_{id}_Plus", "+", MenuIconType.None, MenuButtonStyle.PillButton,
                new Vector2(x + btnW + gap + cardW + gap, y), new Vector2(btnW, h),
                fontSize: 20f, iconSize: 0f, onClick: () => onStep(1), centerAlignText: true);
        }

        private MenuButton CreateMainMenuChevronButton(
            Transform parent,
            string objectName,
            string labelText,
            Vector2 topLeftPos,
            Vector2 size,
            Action onClick)
        {
            GameObject btnObj = CreateUIObject(objectName, parent);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            SetTopLeftRect(rect, topLeftPos, size);

            Image bgImg = btnObj.AddComponent<Image>();
            ConfigureSlicedImage(bgImg, _roundedCardFillSprite, _activeTheme.CardBg);

            GameObject borderObj = CreateUIObject("Border", btnObj.transform);
            StretchFull(borderObj.GetComponent<RectTransform>());
            Image borderImg = borderObj.AddComponent<Image>();
            ConfigureSlicedImage(borderImg, _roundedCardBorderSprite, _activeTheme.CardBorder);
            borderImg.raycastTarget = false;

            TextMeshProUGUI tmp = CreateTMPText(
                "Label",
                btnObj.transform,
                labelText,
                23.5f,
                PrimaryTextColor,
                TextAlignmentOptions.MidlineLeft,
                enableAutoSize: true,
                minFontSize: 17f,
                maxFontSize: 23.5f,
                useMonospaceFont: false);

            RectTransform textRect = tmp.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(28f, 4f);
            textRect.offsetMax = new Vector2(-56f, -4f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.characterSpacing = 0.3f;

            // Minimal thin right chevron ('›')
            if (_iconSprites.TryGetValue(MenuIconType.ChevronRight, out Sprite chevronSprite))
            {
                GameObject chevObj = CreateUIObject("ChevronRight", btnObj.transform);
                RectTransform chevRect = chevObj.GetComponent<RectTransform>();
                chevRect.anchorMin = new Vector2(1f, 0.5f);
                chevRect.anchorMax = new Vector2(1f, 0.5f);
                chevRect.pivot = new Vector2(1f, 0.5f);
                chevRect.anchoredPosition = new Vector2(-24f, 0f);
                chevRect.sizeDelta = new Vector2(20f, 20f);

                Image chevImg = chevObj.AddComponent<Image>();
                chevImg.sprite = chevronSprite;
                chevImg.color = SecondaryTextColor;
                chevImg.raycastTarget = false;
                _allThemedIcons.Add(chevImg);
            }

            MenuButton menuBtn = btnObj.AddComponent<MenuButton>();
            menuBtn.Style = MenuButtonStyle.PrimaryCard;
            menuBtn.BackgroundImage = bgImg;
            menuBtn.BorderImage = borderImg;
            menuBtn.OnPressed = onClick;
            menuBtn.NormalBgColor = _activeTheme.CardBg;
            menuBtn.HoverBgColor = _activeTheme.CardHoverBg;
            menuBtn.PressedBgColor = _activeTheme.CardPressBg;
            menuBtn.NormalBorderColor = _activeTheme.CardBorder;
            menuBtn.HoverBorderColor = _activeTheme.CardGlowBorder;

            _allThemedButtons.Add(menuBtn);
            menuBtn.ApplyVisualState();
            menuBtn.EnsureVRCollider();

            return menuBtn;
        }

        private MenuButton CreateFramelessIconButton(
            Transform parent,
            string objectName,
            MenuIconType iconType,
            Vector2 topLeftPos,
            Vector2 hitSize,
            float iconDrawSize,
            Action onClick,
            out Image iconImage)
        {
            GameObject btnObj = CreateUIObject(objectName, parent);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            SetTopLeftRect(rect, topLeftPos, hitSize);

            // Invisible raycast graphic so PC mouse hover/click and VR collider work without any box frame
            Image hitImg = btnObj.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f);

            GameObject iconObj = CreateUIObject("Icon", btnObj.transform);
            RectTransform iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(iconDrawSize, iconDrawSize);

            iconImage = iconObj.AddComponent<Image>();
            if (_iconSprites.TryGetValue(iconType, out Sprite sp))
            {
                iconImage.sprite = sp;
            }
            iconImage.color = new Color(0.78f, 0.81f, 0.86f, 0.95f);
            iconImage.raycastTarget = false;

            MenuButton menuBtn = btnObj.AddComponent<MenuButton>();
            menuBtn.Style = MenuButtonStyle.FramelessIcon;
            menuBtn.BackgroundImage = hitImg;
            menuBtn.IconImage = iconImage;
            menuBtn.NormalBgColor = new Color(1f, 1f, 1f, 0f);
            menuBtn.HoverBgColor = new Color(1f, 1f, 1f, 0f);
            menuBtn.PressedBgColor = new Color(1f, 1f, 1f, 0f);
            menuBtn.NormalIconColor = new Color(0.78f, 0.81f, 0.86f, 0.95f);
            menuBtn.HoverIconColor = Color.white;
            menuBtn.OnPressed = onClick;
            menuBtn.ApplyVisualState();
            menuBtn.EnsureVRCollider();
            _framelessMediaButtons.Add(menuBtn);

            return menuBtn;
        }

        private MenuButton CreateStyledButton(
            Transform parent,
            string objectName,
            string labelText,
            MenuIconType iconType,
            MenuButtonStyle style,
            Vector2 topLeftPos,
            Vector2 size,
            float fontSize,
            float iconSize,
            Action onClick,
            bool centerAlignText = false)
        {
            GameObject btnObj = CreateUIObject(objectName, parent);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            SetTopLeftRect(rect, topLeftPos, size);

            bool isPill = style == MenuButtonStyle.PillButton || style == MenuButtonStyle.DangerLeave;
            Sprite fillSprite = isPill ? _roundedPillFillSprite : _roundedCardFillSprite;
            Sprite borderSprite = isPill ? _roundedPillBorderSprite : _roundedCardBorderSprite;

            Image bgImg = btnObj.AddComponent<Image>();
            ConfigureSlicedImage(bgImg, fillSprite, _activeTheme.CardBg);

            GameObject borderObj = CreateUIObject("Border", btnObj.transform);
            StretchFull(borderObj.GetComponent<RectTransform>());
            Image borderImg = borderObj.AddComponent<Image>();
            ConfigureSlicedImage(borderImg, borderSprite, _activeTheme.CardBorder);
            borderImg.raycastTarget = false;

            float textLeftOffset = centerAlignText ? 10f : 16f;
            if (iconType != MenuIconType.None && iconSize > 0.1f && _iconSprites.TryGetValue(iconType, out Sprite iconSprite))
            {
                GameObject iconObj = CreateUIObject("Icon", btnObj.transform);
                RectTransform iconRect = iconObj.GetComponent<RectTransform>();
                float iconMarginX = style == MenuButtonStyle.PrimaryCard ? 18f : 12f;
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = new Vector2(iconMarginX, 0f);
                iconRect.sizeDelta = new Vector2(iconSize, iconSize);

                Image iconImg = iconObj.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.color = style == MenuButtonStyle.DangerLeave ? _activeTheme.DangerText : _activeTheme.AccentIcon;
                iconImg.raycastTarget = false;

                if (style == MenuButtonStyle.DangerLeave)
                {
                    _dangerIcons.Add(iconImg);
                }
                else
                {
                    _allThemedIcons.Add(iconImg);
                }

                if (!centerAlignText)
                {
                    textLeftOffset = iconMarginX + iconSize + (style == MenuButtonStyle.PrimaryCard ? 12f : 8f);
                }
                else if (!string.IsNullOrEmpty(labelText))
                {
                    textLeftOffset = iconMarginX + iconSize + 6f;
                }
            }

            if (!string.IsNullOrEmpty(labelText))
            {
                Color textColor = style == MenuButtonStyle.DangerLeave ? _activeTheme.DangerText : PrimaryTextColor;
                TextAlignmentOptions align = centerAlignText ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
                TextMeshProUGUI tmp = CreateTMPText(
                    "Label",
                    btnObj.transform,
                    labelText,
                    fontSize,
                    textColor,
                    align,
                    enableAutoSize: true,
                    minFontSize: Mathf.Max(10.5f, fontSize * 0.65f),
                    maxFontSize: fontSize,
                    useMonospaceFont: false);

                if (style == MenuButtonStyle.DangerLeave)
                {
                    _dangerTexts.Add(tmp);
                }

                RectTransform textRect = tmp.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(textLeftOffset, 3f);
                textRect.offsetMax = new Vector2(-10f, -3f);
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
                tmp.characterSpacing = 0.3f;
            }

            MenuButton menuBtn = btnObj.AddComponent<MenuButton>();
            menuBtn.Style = style;
            menuBtn.BackgroundImage = bgImg;
            menuBtn.BorderImage = borderImg;
            menuBtn.OnPressed = onClick;

            if (style == MenuButtonStyle.DangerLeave)
            {
                menuBtn.NormalBgColor = _activeTheme.DangerBg;
                menuBtn.HoverBgColor = _activeTheme.DangerHoverBg;
                menuBtn.PressedBgColor = _activeTheme.DangerPressBg;
                menuBtn.NormalBorderColor = _activeTheme.DangerBorder;
                menuBtn.HoverBorderColor = _activeTheme.DangerHoverBorder;
                _dangerButtons.Add(menuBtn);
            }
            else
            {
                menuBtn.NormalBgColor = _activeTheme.CardBg;
                menuBtn.HoverBgColor = _activeTheme.CardHoverBg;
                menuBtn.PressedBgColor = _activeTheme.CardPressBg;
                menuBtn.NormalBorderColor = _activeTheme.CardBorder;
                menuBtn.HoverBorderColor = _activeTheme.CardGlowBorder;
                _allThemedButtons.Add(menuBtn);
            }

            menuBtn.ApplyVisualState();
            menuBtn.EnsureVRCollider();

            return menuBtn;
        }

        private GameObject CreateCircularBackButton(Transform parent, Vector2 topLeftPos, float diameter, Action onClick)
        {
            GameObject btnObj = CreateUIObject("Btn_BackCircle", parent);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            SetTopLeftRect(rect, topLeftPos, new Vector2(diameter, diameter));

            Image bgImg = btnObj.AddComponent<Image>();
            bgImg.sprite = _circleFillSprite;
            bgImg.color = _activeTheme.CardBg;

            GameObject borderObj = CreateUIObject("Border", btnObj.transform);
            StretchFull(borderObj.GetComponent<RectTransform>());
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.sprite = _circleBorderSprite;
            borderImg.color = _activeTheme.CardBorder;
            borderImg.raycastTarget = false;

            if (_iconSprites.TryGetValue(MenuIconType.BackArrow, out Sprite arrowSprite))
            {
                GameObject iconObj = CreateUIObject("ArrowIcon", btnObj.transform);
                RectTransform iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                iconRect.sizeDelta = new Vector2(diameter * 0.50f, diameter * 0.50f);

                Image iconImg = iconObj.AddComponent<Image>();
                iconImg.sprite = arrowSprite;
                iconImg.color = PrimaryTextColor;
                iconImg.raycastTarget = false;
                _primaryThemedIcons.Add(iconImg);
            }

            MenuButton menuBtn = btnObj.AddComponent<MenuButton>();
            menuBtn.Style = MenuButtonStyle.BackCircle;
            menuBtn.BackgroundImage = bgImg;
            menuBtn.BorderImage = borderImg;
            menuBtn.NormalBgColor = _activeTheme.CardBg;
            menuBtn.HoverBgColor = _activeTheme.CardHoverBg;
            menuBtn.PressedBgColor = _activeTheme.CardPressBg;
            menuBtn.NormalBorderColor = _activeTheme.CardBorder;
            menuBtn.HoverBorderColor = _activeTheme.CardGlowBorder;
            menuBtn.OnPressed = onClick;
            menuBtn.ApplyVisualState();
            menuBtn.EnsureVRCollider();

            _allThemedButtons.Add(menuBtn);
            return btnObj;
        }

        private GameObject CreatePageContainer(MenuPage pageType, string name, Transform parent)
        {
            GameObject page = CreateUIObject(name, parent);
            RectTransform rt = page.GetComponent<RectTransform>();
            StretchFull(rt);

            CanvasGroup cg = page.AddComponent<CanvasGroup>();
            cg.alpha = 1f;

            _pageObjects[pageType] = page;
            _pageCanvasGroups[pageType] = cg;
            _pageRects[pageType] = rt;
            return page;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 2; // Layer 2: Ignore Raycast (prevents Gorilla Tag locomotion physics from treating UI as solid)
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void SetTopLeftRect(RectTransform rect, Vector2 topLeftPosition, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = topLeftPosition;
            rect.sizeDelta = size;
        }

        private static void SetBottomLeftRect(RectTransform rect, Vector2 bottomLeftPosition, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = bottomLeftPosition;
            rect.sizeDelta = size;
        }

        private static void SetBottomRightRect(RectTransform rect, Vector2 bottomRightPosition, Vector2 size)
        {
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = bottomRightPosition;
            rect.sizeDelta = size;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private TextMeshProUGUI CreateTMPText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            bool enableAutoSize = false,
            float minFontSize = 11f,
            float maxFontSize = 28f,
            bool useMonospaceFont = false)
        {
            GameObject go = CreateUIObject(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();

            if (useMonospaceFont)
            {
                _monospaceTexts.Add(tmp);
            }

            TMP_FontAsset targetFont = _gorillaTagFontAsset != null
                ? _gorillaTagFontAsset
                : (useMonospaceFont
                    ? (_modernMonoFontAsset != null ? _modernMonoFontAsset : _modernUiFontAsset)
                    : _modernUiFontAsset);

            if (targetFont != null)
            {
                tmp.font = targetFont;
                if (targetFont.material != null)
                {
                    tmp.fontSharedMaterial = targetFont.material;
                }
            }

            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.richText = true;
            tmp.raycastTarget = false;
            tmp.extraPadding = true;
            tmp.enableAutoSizing = enableAutoSize;
            if (enableAutoSize)
            {
                tmp.fontSizeMin = minFontSize;
                tmp.fontSizeMax = maxFontSize;
            }
            tmp.overflowMode = TextOverflowModes.Ellipsis;

            _allMenuTmpTexts.Add(tmp);
            if (color == PrimaryTextColor)
            {
                _primaryThemedTexts.Add(tmp);
                tmp.color = _activeTheme.PrimaryText;
            }
            else if (color == SecondaryTextColor)
            {
                _secondaryThemedTexts.Add(tmp);
                tmp.color = _activeTheme.SecondaryText;
            }

            ApplyThinTextOutline(tmp);
            return tmp;
        }

        // =====================================================================
        // 13. High-DPI (256x256) Procedural 9-Slice Sprites & Smooth Gaussian Glow
        // =====================================================================
        private void GenerateProceduralSpritesAndIcons()
        {
            // High-DPI 256x256 9-slice sprites rendered at pixelsPerUnitMultiplier = 2.0f:
            // - Main Panel: 32px texture radius -> 16px crisp visual radius
            // - Buttons & Pills: 22px texture radius -> 11px crisp visual radius
            // - Crisp 1px borders (2.0f texture thickness / 2.0f PPU = 1.0px visual border)
            _roundedPanelFillSprite         = CreateRoundedRectSprite(256, 32f, 0f, isBorderOnly: false, borderSlice: 32);
            _roundedPanelBorderSprite       = CreateRoundedRectSprite(256, 32f, 2.0f, isBorderOnly: true, borderSlice: 32);

            _roundedCardFillSprite          = CreateRoundedRectSprite(256, 22f, 0f, isBorderOnly: false, borderSlice: 22);
            _roundedCardBorderSprite        = CreateRoundedRectSprite(256, 22f, 2.0f, isBorderOnly: true, borderSlice: 22);

            _roundedPillFillSprite          = CreateRoundedRectSprite(256, 20f, 0f, isBorderOnly: false, borderSlice: 20);
            _roundedPillBorderSprite        = CreateRoundedRectSprite(256, 20f, 2.0f, isBorderOnly: true, borderSlice: 20);

            _roundedCoverBlackOutlineSprite = CreateRoundedRectSprite(256, 22f, 3.6f, isBorderOnly: true, borderSlice: 22);

            _circleFillSprite               = CreateRoundedRectSprite(128, 60f, 0f, isBorderOnly: false, borderSlice: 0);
            _circleBorderSprite             = CreateRoundedRectSprite(128, 60f, 2.0f, isBorderOnly: true, borderSlice: 0);

            _radialAmbientGlowSprite        = CreateRadialGlowSprite(256);
            _leftEdgeFadeSprite             = CreateHorizontalGradientSprite(48, fadeLeftToRight: true);
            _rightEdgeFadeSprite            = CreateHorizontalGradientSprite(48, fadeLeftToRight: false);
            _analogClockFaceSprite          = CreateAnalogClockFaceSprite(96);
            _clockHandSprite                = CreateClockHandSprite(16, 48);
            _batteryOutlineSprite           = CreateBatteryOutlineSprite(64, 32);

            foreach (MenuIconType iconType in Enum.GetValues(typeof(MenuIconType)))
            {
                if (iconType != MenuIconType.None)
                {
                    _iconSprites[iconType] = CreateIconSprite(iconType);
                }
            }
        }

        private static Sprite CreateRoundedRectSprite(int size, float radius, float borderThickness, bool isBorderOnly, int borderSlice)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            Vector2 halfSize = new Vector2(half - 1.5f, half - 1.5f);
            float r = Mathf.Min(radius, half - 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (halfSize - new Vector2(r, r));
                    float dist = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;

                    float alpha;
                    if (!isBorderOnly)
                    {
                        alpha = Mathf.Clamp01(0.5f - dist);
                    }
                    else
                    {
                        float outerAlpha = Mathf.Clamp01(0.5f - dist);
                        float innerAlpha = Mathf.Clamp01(0.5f - (dist + borderThickness));
                        alpha = Mathf.Clamp01(outerAlpha - innerAlpha);
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            Vector4 border = borderSlice > 0
                ? new Vector4(borderSlice, borderSlice, borderSlice, borderSlice)
                : Vector4.zero;

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite CreateRadialGlowSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(0.5f, 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 uv = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    float r = Vector2.Distance(uv, center) * 2f;
                    if (r >= 1f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Bright smooth Gaussian radial falloff + zero-edge window + sub-LSB Bayer dither
                    float gaussian = Mathf.Exp(-r * r * 2.9f);
                    float edgeWindow = Mathf.Clamp01(1f - r * r);
                    edgeWindow = edgeWindow * edgeWindow;
                    float alpha = Mathf.Clamp01(gaussian * edgeWindow * 1.15f);

                    float dither = (((x * 7 + y * 13) & 15) / 15f - 0.5f) * (0.65f / 255f);
                    alpha = Mathf.Clamp01(alpha + dither);

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateHorizontalGradientSprite(int width, bool fadeLeftToRight)
        {
            const int height = 8;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[width * height];
            for (int x = 0; x < width; x++)
            {
                float t = (float)x / Mathf.Max(1, width - 1);
                float alpha = fadeLeftToRight ? (1f - t) : t;
                alpha = alpha * alpha;
                Color c = new Color(1f, 1f, 1f, alpha);
                for (int y = 0; y < height; y++)
                {
                    pixels[y * width + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateAnalogClockFaceSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            Vector2 c = new Vector2(0.5f, 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    // Outer circular ring
                    float ring = Mathf.Abs(Vector2.Distance(p, c) - 0.43f) - 0.032f;
                    // 4 cardinal tick marks (12, 3, 6, 9)
                    float tick12 = SdfSegment(p, new Vector2(0.50f, 0.74f), new Vector2(0.50f, 0.84f), 0.024f);
                    float tick6  = SdfSegment(p, new Vector2(0.50f, 0.16f), new Vector2(0.50f, 0.26f), 0.024f);
                    float tick3  = SdfSegment(p, new Vector2(0.74f, 0.50f), new Vector2(0.84f, 0.50f), 0.024f);
                    float tick9  = SdfSegment(p, new Vector2(0.16f, 0.50f), new Vector2(0.26f, 0.50f), 0.024f);
                    // Center dot
                    float centerDot = Vector2.Distance(p, c) - 0.052f;

                    float d = Mathf.Min(ring, Mathf.Min(Mathf.Min(tick12, tick6), Mathf.Min(tick3, tick9)));
                    d = Mathf.Min(d, centerDot);
                    float a = Mathf.Clamp01(0.5f - d * size * 0.85f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateClockHandSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / width, (y + 0.5f) / height);
                    float d = SdfSegment(p, new Vector2(0.5f, 0.15f), new Vector2(0.5f, 0.88f), 0.22f);
                    float a = Mathf.Clamp01(0.5f - d * width * 0.90f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.14f), 100f);
        }

        private static Sprite CreateBatteryOutlineSprite(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / width, (y + 0.5f) / height);

                    // Main battery shell: x in [0.05..0.85], y in [0.12..0.88] -> center (0.45, 0.50), half (0.40, 0.38)
                    float shellOuter = SdfBox(p, new Vector2(0.45f, 0.50f), new Vector2(0.40f, 0.38f));
                    float shellInner = SdfBox(p, new Vector2(0.45f, 0.50f), new Vector2(0.34f, 0.27f));
                    float shellRing = Mathf.Max(shellOuter, -shellInner);

                    // Positive terminal nub on right: x in [0.87..0.95], y in [0.33..0.67] -> center (0.91, 0.50), half (0.04, 0.17)
                    float nub = SdfBox(p, new Vector2(0.91f, 0.50f), new Vector2(0.04f, 0.17f));

                    float d = Mathf.Min(shellRing, nub);
                    float a = Mathf.Clamp01(0.5f - d * height * 1.4f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateIconSprite(MenuIconType type)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    float a = EvaluateIconAlpha(type, p);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float EvaluateIconAlpha(MenuIconType type, Vector2 p)
        {
            switch (type)
            {
                case MenuIconType.ChevronRight:
                {
                    // Thin minimalist right chevron ('›') matching 3556ff20.jpeg
                    float topArm = SdfSegment(p, new Vector2(0.36f, 0.78f), new Vector2(0.66f, 0.50f), 0.032f);
                    float botArm = SdfSegment(p, new Vector2(0.66f, 0.50f), new Vector2(0.36f, 0.22f), 0.032f);
                    return SmoothCoverage(Mathf.Min(topArm, botArm));
                }

                case MenuIconType.MediaPrev:
                {
                    // Thin-stroke monochrome |◁ icon matching 3556ff20.jpeg
                    const float stroke = 0.025f;
                    float leftBar = SdfSegment(p, new Vector2(0.22f, 0.23f), new Vector2(0.22f, 0.77f), stroke);
                    float triTop = SdfSegment(p, new Vector2(0.32f, 0.50f), new Vector2(0.76f, 0.77f), stroke);
                    float triBot = SdfSegment(p, new Vector2(0.32f, 0.50f), new Vector2(0.76f, 0.23f), stroke);
                    float triRight = SdfSegment(p, new Vector2(0.76f, 0.23f), new Vector2(0.76f, 0.77f), stroke);
                    float d = Mathf.Min(Mathf.Min(leftBar, triTop), Mathf.Min(triBot, triRight));
                    return SmoothCoverage(d);
                }

                case MenuIconType.MediaPlay:
                {
                    // Thin-stroke hollow triangle ▷ matching 3556ff20.jpeg
                    const float stroke = 0.026f;
                    float leftVert = SdfSegment(p, new Vector2(0.26f, 0.20f), new Vector2(0.26f, 0.80f), stroke);
                    float topEdge = SdfSegment(p, new Vector2(0.26f, 0.80f), new Vector2(0.78f, 0.50f), stroke);
                    float botEdge = SdfSegment(p, new Vector2(0.26f, 0.20f), new Vector2(0.78f, 0.50f), stroke);
                    return SmoothCoverage(Mathf.Min(leftVert, Mathf.Min(topEdge, botEdge)));
                }

                case MenuIconType.MediaPause:
                {
                    // Thin-stroke pause bars ||
                    const float stroke = 0.030f;
                    float barL = SdfSegment(p, new Vector2(0.36f, 0.22f), new Vector2(0.36f, 0.78f), stroke);
                    float barR = SdfSegment(p, new Vector2(0.64f, 0.22f), new Vector2(0.64f, 0.78f), stroke);
                    return SmoothCoverage(Mathf.Min(barL, barR));
                }

                case MenuIconType.MediaNext:
                {
                    // Thin-stroke monochrome ▷| icon matching 3556ff20.jpeg
                    const float stroke = 0.025f;
                    float rightBar = SdfSegment(p, new Vector2(0.78f, 0.23f), new Vector2(0.78f, 0.77f), stroke);
                    float triTop = SdfSegment(p, new Vector2(0.24f, 0.77f), new Vector2(0.68f, 0.50f), stroke);
                    float triBot = SdfSegment(p, new Vector2(0.24f, 0.23f), new Vector2(0.68f, 0.50f), stroke);
                    float triLeft = SdfSegment(p, new Vector2(0.24f, 0.23f), new Vector2(0.24f, 0.77f), stroke);
                    float d = Mathf.Min(Mathf.Min(rightBar, triTop), Mathf.Min(triBot, triLeft));
                    return SmoothCoverage(d);
                }

                case MenuIconType.CopyClipboard:
                {
                    // Clean two-overlapping-pages copy icon
                    const float stroke = 0.028f;
                    // Front rect (0.34..0.78, 0.18..0.68)
                    float fB = SdfSegment(p, new Vector2(0.34f, 0.18f), new Vector2(0.78f, 0.18f), stroke);
                    float fT = SdfSegment(p, new Vector2(0.34f, 0.68f), new Vector2(0.78f, 0.68f), stroke);
                    float fL = SdfSegment(p, new Vector2(0.34f, 0.18f), new Vector2(0.34f, 0.68f), stroke);
                    float fR = SdfSegment(p, new Vector2(0.78f, 0.18f), new Vector2(0.78f, 0.68f), stroke);
                    // Back rect L-shape (0.22..0.64, 0.34..0.82)
                    float bT = SdfSegment(p, new Vector2(0.22f, 0.82f), new Vector2(0.64f, 0.82f), stroke);
                    float bL = SdfSegment(p, new Vector2(0.22f, 0.34f), new Vector2(0.22f, 0.82f), stroke);
                    float d = Mathf.Min(Mathf.Min(Mathf.Min(fB, fT), Mathf.Min(fL, fR)), Mathf.Min(bT, bL));
                    return SmoothCoverage(d);
                }

                case MenuIconType.Checkmark:
                {
                    const float stroke = 0.040f;
                    float s1 = SdfSegment(p, new Vector2(0.22f, 0.48f), new Vector2(0.42f, 0.28f), stroke);
                    float s2 = SdfSegment(p, new Vector2(0.42f, 0.28f), new Vector2(0.80f, 0.72f), stroke);
                    return SmoothCoverage(Mathf.Min(s1, s2));
                }

                case MenuIconType.PlayerAvatar:
                {
                    float head = Vector2.Distance(p, new Vector2(0.50f, 0.67f)) - 0.14f;
                    float shoulders = SdfArcShoulders(p, new Vector2(0.50f, 0.24f), 0.27f, 0.19f);
                    return SmoothCoverage(Mathf.Min(head, shoulders));
                }

                case MenuIconType.MapPin:
                {
                    float pinHead = Vector2.Distance(p, new Vector2(0.50f, 0.64f)) - 0.15f;
                    float pinHole = Vector2.Distance(p, new Vector2(0.50f, 0.64f)) - 0.055f;
                    float pinTip = SdfSegment(p, new Vector2(0.50f, 0.54f), new Vector2(0.50f, 0.36f), 0.06f);
                    float baseLine1 = SdfSegment(p, new Vector2(0.22f, 0.24f), new Vector2(0.50f, 0.32f), 0.030f);
                    float baseLine2 = SdfSegment(p, new Vector2(0.50f, 0.32f), new Vector2(0.78f, 0.24f), 0.030f);

                    float pin = SmoothCoverage(Mathf.Min(pinHead, pinTip)) - SmoothCoverage(pinHole);
                    float mapBase = SmoothCoverage(Mathf.Min(baseLine1, baseLine2)) * 0.85f;
                    return Mathf.Clamp01(Mathf.Max(pin, mapBase));
                }

                case MenuIconType.LeaveDoor:
                {
                    float door = SdfBox(p, new Vector2(0.35f, 0.50f), new Vector2(0.15f, 0.30f));
                    float arrowShaft = SdfSegment(p, new Vector2(0.48f, 0.50f), new Vector2(0.82f, 0.50f), 0.036f);
                    float arrowTop = SdfSegment(p, new Vector2(0.68f, 0.64f), new Vector2(0.83f, 0.50f), 0.036f);
                    float arrowBot = SdfSegment(p, new Vector2(0.68f, 0.36f), new Vector2(0.83f, 0.50f), 0.036f);

                    float d = Mathf.Min(door, Mathf.Min(arrowShaft, Mathf.Min(arrowTop, arrowBot)));
                    return SmoothCoverage(d);
                }

                case MenuIconType.BackArrow:
                {
                    float shaft = SdfSegment(p, new Vector2(0.24f, 0.50f), new Vector2(0.78f, 0.50f), 0.038f);
                    float wingTop = SdfSegment(p, new Vector2(0.23f, 0.50f), new Vector2(0.48f, 0.74f), 0.038f);
                    float wingBot = SdfSegment(p, new Vector2(0.23f, 0.50f), new Vector2(0.48f, 0.26f), 0.038f);
                    return SmoothCoverage(Mathf.Min(shaft, Mathf.Min(wingTop, wingBot)));
                }

                case MenuIconType.SettingsGear:
                {
                    Vector2 c = new Vector2(0.50f, 0.50f);
                    Vector2 dVec = p - c;
                    float dist = dVec.magnitude;
                    float angle = Mathf.Atan2(dVec.y, dVec.x);
                    float teethWave = Mathf.Cos(angle * 6f) * 0.045f;
                    float outerGear = dist - (0.28f + teethWave);
                    float innerHole = dist - 0.12f;
                    return Mathf.Clamp01(SmoothCoverage(outerGear) - SmoothCoverage(innerHole));
                }

                case MenuIconType.SaveDisk:
                {
                    float trayBottom = SdfSegment(p, new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.22f), 0.035f);
                    float trayLeft = SdfSegment(p, new Vector2(0.22f, 0.22f), new Vector2(0.22f, 0.42f), 0.035f);
                    float trayRight = SdfSegment(p, new Vector2(0.78f, 0.22f), new Vector2(0.78f, 0.42f), 0.035f);
                    float arrowShaft = SdfSegment(p, new Vector2(0.50f, 0.78f), new Vector2(0.50f, 0.36f), 0.038f);
                    float arrowLeft = SdfSegment(p, new Vector2(0.35f, 0.52f), new Vector2(0.50f, 0.35f), 0.038f);
                    float arrowRight = SdfSegment(p, new Vector2(0.65f, 0.52f), new Vector2(0.50f, 0.35f), 0.038f);

                    float tray = Mathf.Min(trayBottom, Mathf.Min(trayLeft, trayRight));
                    float arrow = Mathf.Min(arrowShaft, Mathf.Min(arrowLeft, arrowRight));
                    return SmoothCoverage(Mathf.Min(tray, arrow));
                }

                case MenuIconType.MusicNote:
                {
                    // Minimalist beamed eighth notes icon matching settings gear weight
                    const float stroke = 0.036f;
                    float noteL = Vector2.Distance(p, new Vector2(0.31f, 0.28f)) - 0.095f;
                    float noteR = Vector2.Distance(p, new Vector2(0.67f, 0.33f)) - 0.095f;
                    float stemL = SdfSegment(p, new Vector2(0.37f, 0.30f), new Vector2(0.37f, 0.74f), stroke);
                    float stemR = SdfSegment(p, new Vector2(0.73f, 0.35f), new Vector2(0.73f, 0.79f), stroke);
                    float beam  = SdfSegment(p, new Vector2(0.37f, 0.74f), new Vector2(0.73f, 0.79f), 0.048f);
                    float d = Mathf.Min(Mathf.Min(noteL, noteR), Mathf.Min(beam, Mathf.Min(stemL, stemR)));
                    return SmoothCoverage(d);
                }

                default:
                    return 0f;
            }
        }

        private static float SdfSegment(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - radius;
        }

        private static float SdfBox(Vector2 p, Vector2 center, Vector2 halfExtents)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - halfExtents;
            return Vector2.Max(d, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
        }

        private static float SdfArcShoulders(Vector2 p, Vector2 center, float rx, float ry)
        {
            if (p.y < center.y) return 1f;
            Vector2 norm = new Vector2((p.x - center.x) / rx, (p.y - center.y) / ry);
            return (norm.magnitude - 1f) * Mathf.Min(rx, ry);
        }

        private static float SmoothCoverage(float sdfDistance)
        {
            return Mathf.Clamp01(0.5f - sdfDistance * 46f);
        }

        private void OnDestroy()
        {
            DestroyTrackedBeacon();
            if (MediaController.Instance != null)
            {
                MediaController.Instance.OnMediaStateChanged -= SyncMediaWidgetFromController;
            }
            RestoreCursorIfOverridden();
        }
    }
}
