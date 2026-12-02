using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GorillaPad
{
    /// <summary>
    /// Handles Target Selection Mode before opening Player Checker using GunLibrary's GunPointer + GunLine model:
    /// - In VR: Renders GunPointer sphere + GUI/Text Shader GunLine from the active hand.
    ///   Pull Trigger to select a player's VRRig; Grip / B / Y cancels.
    /// - On PC: Raycasts from Camera.main through the mouse cursor with the GunPointer sphere + HUD hint;
    ///   Left-Click selects a player's VRRig; Right-Click / L / Esc cancels.
    /// Zero per-frame heap allocations (uses Physics.RaycastNonAlloc and FillActiveSceneVRRigs buffer).
    /// </summary>
    public class PlayerCheckerSelector : MonoBehaviour
    {
        public static PlayerCheckerSelector Instance { get; private set; }

        public bool IsSelecting { get; private set; }

        private MenuActivationMode _selectionMode;
        private MenuAnchorHand _laserHand;
        private Action<PlayerCheckerData> _onPlayerSelected;
        private Action _onSelectionCancelled;

        // GunLibrary-style GunPointer & GunLine
        public GameObject GunPointer { get; private set; }
        public LineRenderer GunLine { get; private set; }
        private GameObject _gunLineObject;
        private Material _gunPointerMaterial;
        private Material _gunLineMaterial;

        private VRRig _currentlyHoveredRig;
        private float _selectionStartTime;
        private bool _wasTriggerHeldOnEnter;
        private bool _wasCancelHeldOnEnter;
        private Vector3 _smoothedGunPos;
        private bool _hasSmoothedGunPos;

        // Pre-allocated buffers (zero GC per frame)
        private readonly RaycastHit[] _rayHitsBuffer = new RaycastHit[32];
        private readonly List<VRRig> _rigsBuffer = new List<VRRig>(24);

        private static readonly Color IdlePointerColor = new Color(0.28f, 0.56f, 0.85f, 0.92f);
        private static readonly Color LockedPointerColor = new Color(0.25f, 0.95f, 0.65f, 0.98f);

        private void Awake()
        {
            Instance = this;
            CreateGunPointerAndLineVisuals();
            SetVisualsActive(false);
        }

        private void CreateGunPointerAndLineVisuals()
        {
            Shader overlayShader = Shader.Find("GUI/Text Shader") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");

            // 1. GunPointer Sphere (matching GunLibrary.cs PrimitiveType.Sphere + GUI/Text Shader)
            GunPointer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            GunPointer.name = "GorillaPad_GunPointer";
            GunPointer.layer = 2;
            GunPointer.transform.SetParent(transform, false);
            GunPointer.transform.localScale = new Vector3(0.14f, 0.14f, 0.14f);

            Collider col = GunPointer.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            Renderer pointerRenderer = GunPointer.GetComponent<Renderer>();
            if (pointerRenderer != null && overlayShader != null)
            {
                _gunPointerMaterial = new Material(overlayShader);
                _gunPointerMaterial.color = IdlePointerColor;
                pointerRenderer.sharedMaterial = _gunPointerMaterial;
            }

            // 2. GunLine LineRenderer (matching GunLibrary.cs GunLine with smooth caps/corners)
            _gunLineObject = new GameObject("GorillaPad_GunLine");
            _gunLineObject.layer = 2;
            _gunLineObject.transform.SetParent(transform, false);

            GunLine = _gunLineObject.AddComponent<LineRenderer>();
            GunLine.positionCount = 2;
            GunLine.startWidth = 0.025f;
            GunLine.endWidth = 0.025f;
            GunLine.useWorldSpace = true;
            GunLine.numCapVertices = 10;
            GunLine.numCornerVertices = 5;

            if (overlayShader != null)
            {
                _gunLineMaterial = new Material(overlayShader);
                GunLine.sharedMaterial = _gunLineMaterial;
            }

            GunLine.startColor = IdlePointerColor;
            GunLine.endColor = new Color(IdlePointerColor.r, IdlePointerColor.g, IdlePointerColor.b, 0.5f);
        }

        private void SetVisualsActive(bool active)
        {
            if (_gunLineObject != null && _gunLineObject.activeSelf != active)
                _gunLineObject.SetActive(active);

            if (GunPointer != null && GunPointer.activeSelf != active)
                GunPointer.SetActive(active);
        }

        public void BeginSelection(
            MenuActivationMode mode,
            MenuAnchorHand vrHand,
            Action<PlayerCheckerData> onSelected,
            Action onCancelled)
        {
            _selectionMode = mode;
            _laserHand = vrHand;
            _onPlayerSelected = onSelected;
            _onSelectionCancelled = onCancelled;
            _currentlyHoveredRig = null;
            _hasSmoothedGunPos = false;
            _selectionStartTime = Time.unscaledTime;

            _wasTriggerHeldOnEnter = IsVRTriggerPressed(vrHand);
            _wasCancelHeldOnEnter = IsVRCancelPressed();

            IsSelecting = true;

            if (_selectionMode == MenuActivationMode.PC)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public void CancelSelection(bool invokeCallback = true)
        {
            if (!IsSelecting) return;

            IsSelecting = false;
            _currentlyHoveredRig = null;
            _hasSmoothedGunPos = false;
            SetVisualsActive(false);

            if (invokeCallback)
            {
                _onSelectionCancelled?.Invoke();
            }
        }

        private void Update()
        {
            if (!IsSelecting) return;

            bool pastEntryGrace = (Time.unscaledTime - _selectionStartTime) > 0.22f;

            if (_selectionMode == MenuActivationMode.VR)
            {
                UpdateVRSelection(pastEntryGrace);
            }
            else
            {
                UpdatePCSelection(pastEntryGrace);
            }
        }

        private void UpdateVRSelection(bool pastEntryGrace)
        {
            Transform handTransform = GetVRHandTransform(_laserHand);
            if (handTransform == null)
            {
                CancelSelection(true);
                return;
            }

            float playerScale = GetLocalPlayerScale();
            Vector3 handPos = handTransform.position;
            Vector3 direction = handTransform.forward;
            Vector3 rayOrigin = handPos + (direction * (0.25f * playerScale));

            UpdateGunPointerAndLine(handPos, new Ray(rayOrigin, direction), showGunLine: true, maxDistance: 512f, playerScale: playerScale);

            bool triggerNow = IsVRTriggerPressed(_laserHand);
            bool cancelNow = IsVRCancelPressed();

            if (!triggerNow) _wasTriggerHeldOnEnter = false;
            if (!cancelNow) _wasCancelHeldOnEnter = false;

            if (!pastEntryGrace) return;

            if (cancelNow && !_wasCancelHeldOnEnter)
            {
                CancelSelection(true);
                return;
            }

            if (triggerNow && !_wasTriggerHeldOnEnter && _currentlyHoveredRig != null)
            {
                CompleteSelectionWithRig(_currentlyHoveredRig);
            }
        }

        private void UpdatePCSelection(bool pastEntryGrace)
        {
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            Camera cam = GetActiveMainCamera();
            if (cam != null)
            {
                Vector3 mousePos = GetMouseScreenPosition();
                Ray mouseRay = cam.ScreenPointToRay(mousePos);
                UpdateGunPointerAndLine(mouseRay.origin, mouseRay, showGunLine: false, maxDistance: 120f, playerScale: 1f);
            }

            if (!pastEntryGrace) return;

            if (WasRightMousePressedThisFrame() || WasCancelKeyPressedThisFrame())
            {
                CancelSelection(true);
                return;
            }

            if (WasLeftMousePressedThisFrame() && _currentlyHoveredRig != null)
            {
                CompleteSelectionWithRig(_currentlyHoveredRig);
            }
        }

        private static float GetLocalPlayerScale()
        {
            try
            {
                if (GorillaLocomotion.GTPlayer.Instance != null)
                {
                    return Mathf.Max(0.25f, GorillaLocomotion.GTPlayer.Instance.scale);
                }
            }
            catch { }
            return 1f;
        }

        private static Camera GetActiveMainCamera()
        {
            if (Camera.main != null) return Camera.main;

            if (GorillaTagger.Instance != null && GorillaTagger.Instance.mainCamera != null)
            {
                Camera c = GorillaTagger.Instance.mainCamera.GetComponent<Camera>();
                if (c != null) return c;
            }

            return Camera.current;
        }

        private void CompleteSelectionWithRig(VRRig selectedRig)
        {
            IsSelecting = false;
            _hasSmoothedGunPos = false;
            SetVisualsActive(false);

            PlayerCheckerData data = RoomInfoExporter.InspectVRRig(selectedRig);
            _onPlayerSelected?.Invoke(data);
        }

        private void UpdateGunPointerAndLine(Vector3 lineStartPos, Ray ray, bool showGunLine, float maxDistance, float playerScale)
        {
            _currentlyHoveredRig = null;
            Vector3 pointerPos = ray.origin + ray.direction * Mathf.Min(maxDistance, 45f);

            int hitCount = Physics.RaycastNonAlloc(ray, _rayHitsBuffer, maxDistance, ~0, QueryTriggerInteraction.Collide);
            float closestWorldHitDist = maxDistance;
            float closestRigHitDist = maxDistance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _rayHitsBuffer[i];
                if (hit.collider == null) continue;

                VRRig hitRig = hit.collider.GetComponentInParent<VRRig>();
                if (IsSelectableOtherPlayerRig(hitRig))
                {
                    if (hit.distance < closestRigHitDist)
                    {
                        closestRigHitDist = hit.distance;
                        _currentlyHoveredRig = hitRig;
                        pointerPos = hit.point;
                    }
                }
                else if (!hit.collider.isTrigger && hit.distance < closestWorldHitDist)
                {
                    if (GorillaLocomotion.GTPlayer.Instance == null ||
                        !hit.collider.transform.IsChildOf(GorillaLocomotion.GTPlayer.Instance.transform))
                    {
                        closestWorldHitDist = hit.distance;
                        if (_currentlyHoveredRig == null)
                        {
                            pointerPos = hit.point;
                        }
                    }
                }
            }

            // Proximity cone check over active VRRigs so rigs without blocking colliders are still cleanly selectable
            if (_currentlyHoveredRig == null)
            {
                RoomInfoExporter.FillActiveSceneVRRigs(_rigsBuffer);
                float bestPerpDist = 0.55f * playerScale;

                for (int i = 0; i < _rigsBuffer.Count; i++)
                {
                    VRRig candidate = _rigsBuffer[i];
                    if (!IsSelectableOtherPlayerRig(candidate)) continue;

                    Vector3 rigCenter = candidate.transform.position + Vector3.up * (0.15f * playerScale);
                    Vector3 toRig = rigCenter - ray.origin;
                    float alongRay = Vector3.Dot(toRig, ray.direction);

                    if (alongRay <= 0.15f || alongRay > maxDistance) continue;

                    Vector3 closestPointOnRay = ray.origin + ray.direction * alongRay;
                    float perpDist = Vector3.Distance(rigCenter, closestPointOnRay);

                    if (perpDist < bestPerpDist)
                    {
                        bestPerpDist = perpDist;
                        _currentlyHoveredRig = candidate;
                        pointerPos = rigCenter;
                    }
                }
            }

            bool hasTarget = _currentlyHoveredRig != null;
            if (hasTarget)
            {
                pointerPos = _currentlyHoveredRig.transform.position + Vector3.up * (0.15f * playerScale);
            }

            if (!_hasSmoothedGunPos)
            {
                _smoothedGunPos = pointerPos;
                _hasSmoothedGunPos = true;
            }
            else
            {
                _smoothedGunPos = Vector3.Lerp(_smoothedGunPos, pointerPos, Mathf.Clamp01(Time.unscaledDeltaTime * 28f));
            }

            Color idleColor = MenuManager.Instance != null ? MenuManager.Instance.CurrentThemeAccentColor : IdlePointerColor;
            Color activeColor = hasTarget ? LockedPointerColor : idleColor;

            // GunPointer sphere
            if (GunPointer != null)
            {
                bool showPointer = showGunLine || hasTarget;
                if (GunPointer.activeSelf != showPointer)
                {
                    GunPointer.SetActive(showPointer);
                }

                if (showPointer)
                {
                    GunPointer.transform.position = _smoothedGunPos;
                    float sphereSize = (hasTarget ? 0.18f : 0.12f) * playerScale;
                    GunPointer.transform.localScale = new Vector3(sphereSize, sphereSize, sphereSize);

                    if (_gunPointerMaterial != null)
                    {
                        _gunPointerMaterial.color = activeColor;
                    }
                }
            }

            // GunLine LineRenderer
            if (_gunLineObject != null && GunLine != null)
            {
                if (_gunLineObject.activeSelf != showGunLine)
                {
                    _gunLineObject.SetActive(showGunLine);
                }

                if (showGunLine)
                {
                    float lineWidth = 0.025f * playerScale;
                    GunLine.startWidth = lineWidth;
                    GunLine.endWidth = lineWidth;
                    GunLine.SetPosition(0, lineStartPos);
                    GunLine.SetPosition(1, _smoothedGunPos);
                    GunLine.startColor = activeColor;
                    GunLine.endColor = new Color(activeColor.r, activeColor.g, activeColor.b, 0.5f);
                }
            }
        }

        private static bool IsSelectableOtherPlayerRig(VRRig rig)
        {
            if (rig == null || !rig.gameObject.activeInHierarchy)
                return false;

            if (GorillaTagger.Instance != null && rig == GorillaTagger.Instance.offlineVRRig)
                return false;

            return true;
        }

        private static Transform GetVRHandTransform(MenuAnchorHand hand)
        {
            if (GorillaTagger.Instance != null)
            {
                if (hand == MenuAnchorHand.Left && GorillaTagger.Instance.leftHandTransform != null)
                    return GorillaTagger.Instance.leftHandTransform;

                if (hand == MenuAnchorHand.Right && GorillaTagger.Instance.rightHandTransform != null)
                    return GorillaTagger.Instance.rightHandTransform;
            }

            if (GorillaLocomotion.GTPlayer.Instance != null)
            {
                Transform ctrl = GorillaLocomotion.GTPlayer.Instance.GetControllerTransform(hand == MenuAnchorHand.Left);
                if (ctrl != null)
                    return ctrl;
            }

            return null;
        }

        private static bool IsVRTriggerPressed(MenuAnchorHand hand)
        {
            try
            {
                if (ControllerInputPoller.instance != null)
                {
                    float val = hand == MenuAnchorHand.Left
                        ? ControllerInputPoller.instance.leftControllerIndexFloat
                        : ControllerInputPoller.instance.rightControllerIndexFloat;
                    return val > 0.55f;
                }
            }
            catch { }
            return false;
        }

        private static bool IsVRCancelPressed()
        {
            try
            {
                if (ControllerInputPoller.instance != null)
                {
                    bool grip = ControllerInputPoller.instance.leftGrab ||
                                ControllerInputPoller.instance.rightGrab ||
                                ControllerInputPoller.instance.leftControllerGripFloat > 0.6f ||
                                ControllerInputPoller.instance.rightControllerGripFloat > 0.6f;

                    bool secondary = ControllerInputPoller.instance.leftControllerSecondaryButton ||
                                     ControllerInputPoller.instance.rightControllerSecondaryButton;

                    return grip || secondary;
                }
            }
            catch { }
            return false;
        }

        private static Vector3 GetMouseScreenPosition()
        {
            try
            {
                if (Mouse.current != null)
                {
                    Vector2 pos = Mouse.current.position.ReadValue();
                    return new Vector3(pos.x, pos.y, 0f);
                }
            }
            catch { }

            return Input.mousePosition;
        }

        private static bool WasLeftMousePressedThisFrame()
        {
            try
            {
                if (Mouse.current != null)
                    return Mouse.current.leftButton.wasPressedThisFrame;
            }
            catch { }

            return Input.GetMouseButtonDown(0);
        }

        private static bool WasRightMousePressedThisFrame()
        {
            try
            {
                if (Mouse.current != null)
                    return Mouse.current.rightButton.wasPressedThisFrame;
            }
            catch { }

            return Input.GetMouseButtonDown(1);
        }

        private static bool WasCancelKeyPressedThisFrame()
        {
            try
            {
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.escapeKey.wasPressedThisFrame ||
                        Keyboard.current.lKey.wasPressedThisFrame)
                        return true;
                }
            }
            catch { }

            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.L);
        }

        private void OnGUI()
        {
            if (!IsSelecting || _selectionMode != MenuActivationMode.PC) return;

            GUIStyle bannerStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            bannerStyle.normal.textColor = Color.white;

            string targetName = _currentlyHoveredRig != null
                ? $"TARGET: {RoomInfoExporter.InspectVRRig(_currentlyHoveredRig).Name} (Left-Click to Inspect)"
                : "PLAYER CHECKER: Aim at any player & Left-Click (Right-Click / L / Esc to Cancel)";

            Rect rect = new Rect((Screen.width - 580f) * 0.5f, 24f, 580f, 34f);
            GUI.color = new Color(0.067f, 0.075f, 0.094f, 0.94f);
            GUI.Box(rect, GUIContent.none);
            GUI.color = _currentlyHoveredRig != null ? new Color(0.35f, 0.95f, 0.65f, 1f) : new Color(0.85f, 0.88f, 0.95f, 1f);
            GUI.Label(rect, targetName, bannerStyle);
            GUI.color = Color.white;
        }
    }
}
