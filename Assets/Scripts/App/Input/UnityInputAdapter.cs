using System;
using System.Collections.Generic;
using HexStrategy.Core.Entities;
using HexStrategy.Core.Interfaces;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HexStrategy.App.Input
{
    /// <summary>
    /// Thin Unity Input Adapter implementing IInputProvider.
    /// Translates mouse clicks, Windows hotkeys (GDD 5.6), and UI button triggers into pure C# BattleCommands
    /// and high-level UI/selection events without embedding any game rules.
    /// </summary>
    public sealed class UnityInputAdapter : MonoBehaviour, IInputProvider
    {
        [SerializeField] private Camera _battleCamera;
        [SerializeField] private float _cameraPanSpeed = 8.0f;
        [SerializeField] private float _cameraZoomSpeed = 1.5f;
        [SerializeField] private float _minOrthoSize = 3.5f;
        [SerializeField] private float _maxOrthoSize = 15.5f;

        private readonly Queue<BattleCommand> _commandQueue = new Queue<BattleCommand>();
        private HexCoordinateMapper _mapper = new HexCoordinateMapper();
        private Bounds _cameraBounds = new Bounds(Vector3.zero, new Vector3(20f, 15f, 1f));
        private HexCoord? _lastHoveredHex;
        private bool _isBoardInputEnabled = true;

        public event Action<HexCoord> OnHexClicked;
        public event Action<HexCoord?> OnHexHovered;
        public event Action OnCancelRequested;
        public event Action<int> OnSkillSlotHotkeyPressed;
        public event Action<int> OnTacticalSkillHotkeyPressed;
        public event Action OnWaitHotkeyPressed;
        public event Action OnCycleUnitHotkeyPressed;
        public event Action OnEndTurnHotkeyPressed;
        public event Action OnPauseHotkeyPressed;
        public event Action OnQuickSaveHotkeyPressed;
        public event Action OnQuickLoadHotkeyPressed;
        public event Action OnToggleHelpHotkeyPressed;

        public bool IsBoardInputEnabled => _isBoardInputEnabled;

        public void Configure(Camera battleCamera, HexCoordinateMapper mapper, Bounds cameraBounds)
        {
            _battleCamera = battleCamera != null ? battleCamera : Camera.main;
            _mapper = mapper ?? new HexCoordinateMapper();
            _cameraBounds = cameraBounds;
            _lastHoveredHex = null;
            _commandQueue.Clear();
        }

        public void SetBoardInputEnabled(bool enabled)
        {
            _isBoardInputEnabled = enabled;
            if (!enabled)
            {
                _lastHoveredHex = null;
                OnHexHovered?.Invoke(null);
            }
        }

        public void EnqueueCommand(BattleCommand command)
        {
            _commandQueue.Enqueue(command);
        }

        public void ClearPendingCommands()
        {
            _commandQueue.Clear();
        }

        public bool HasPendingCommand()
        {
            return _commandQueue.Count > 0;
        }

        public BattleCommand PollNextCommand()
        {
            if (_commandQueue.Count == 0)
            {
                throw new InvalidOperationException("No pending BattleCommand in UnityInputAdapter queue.");
            }

            return _commandQueue.Dequeue();
        }

        public void PollUnityInputs(float deltaTime)
        {
            if (WasEscapePressedThisFrame())
            {
                OnPauseHotkeyPressed?.Invoke();
                return;
            }

            if (IsTypingInTextInput())
            {
                return;
            }

            if (WasHelpKeyPressedThisFrame())
            {
                OnToggleHelpHotkeyPressed?.Invoke();
            }

            if (!_isBoardInputEnabled)
            {
                return;
            }

            HandleCameraControls(deltaTime);
            HandleActionHotkeys();
            HandlePointerHoverAndClicks();
        }

        private static bool IsTypingInTextInput()
        {
            EventSystem current = EventSystem.current;
            if (current == null || current.currentSelectedGameObject == null)
            {
                return false;
            }

            InputField inputField = current.currentSelectedGameObject.GetComponent<InputField>();
            return inputField != null && inputField.isFocused;
        }

        private void HandleActionHotkeys()
        {
            bool isPointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (WasRightMousePressedThisFrame() && !isPointerOverUi)
            {
                OnCancelRequested?.Invoke();
            }

            if (WasKeyPressedThisFrame(HotkeyAction.Skill1))
            {
                OnSkillSlotHotkeyPressed?.Invoke(0);
            }
            else if (WasKeyPressedThisFrame(HotkeyAction.Skill2))
            {
                OnSkillSlotHotkeyPressed?.Invoke(1);
            }
            else if (WasKeyPressedThisFrame(HotkeyAction.TacticalSkill1))
            {
                OnTacticalSkillHotkeyPressed?.Invoke(0);
            }
            else if (WasKeyPressedThisFrame(HotkeyAction.TacticalSkill2))
            {
                OnTacticalSkillHotkeyPressed?.Invoke(1);
            }

            if (WasKeyPressedThisFrame(HotkeyAction.Wait))
            {
                OnWaitHotkeyPressed?.Invoke();
            }

            if (WasKeyPressedThisFrame(HotkeyAction.CycleUnit))
            {
                OnCycleUnitHotkeyPressed?.Invoke();
            }

            if (WasKeyPressedThisFrame(HotkeyAction.EndTurn))
            {
                OnEndTurnHotkeyPressed?.Invoke();
            }

            if (WasKeyPressedThisFrame(HotkeyAction.QuickSave))
            {
                OnQuickSaveHotkeyPressed?.Invoke();
            }

            if (WasKeyPressedThisFrame(HotkeyAction.QuickLoad))
            {
                OnQuickLoadHotkeyPressed?.Invoke();
            }
        }

        private void HandlePointerHoverAndClicks()
        {
            Camera cam = _battleCamera != null ? _battleCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                if (_lastHoveredHex.HasValue)
                {
                    _lastHoveredHex = null;
                    OnHexHovered?.Invoke(null);
                }

                return;
            }

            if (!TryGetPointerScreenPosition(out Vector2 screenPos))
            {
                return;
            }

            Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            worldPos.z = 0f;
            HexCoord hovered = _mapper.WorldToHex(worldPos);

            if (!_lastHoveredHex.HasValue || _lastHoveredHex.Value != hovered)
            {
                _lastHoveredHex = hovered;
                OnHexHovered?.Invoke(hovered);
            }

            if (WasLeftMousePressedThisFrame())
            {
                OnHexClicked?.Invoke(hovered);
            }
        }

        private void HandleCameraControls(float deltaTime)
        {
            Camera cam = _battleCamera != null ? _battleCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector2 pan = ReadCameraPanAxis();
            if (pan.sqrMagnitude > 0.0001f)
            {
                Vector3 pos = cam.transform.position;
                pos.x = Mathf.Clamp(pos.x + pan.x * _cameraPanSpeed * deltaTime, _cameraBounds.min.x, _cameraBounds.max.x);
                pos.y = Mathf.Clamp(pos.y + pan.y * _cameraPanSpeed * deltaTime, _cameraBounds.min.y, _cameraBounds.max.y);
                cam.transform.position = pos;
            }

            float scroll = ReadScrollDelta();
            if (Mathf.Abs(scroll) > 0.001f && cam.orthographic)
            {
                cam.orthographicSize = Mathf.Clamp(
                    cam.orthographicSize - scroll * _cameraZoomSpeed,
                    _minOrthoSize,
                    _maxOrthoSize);
            }
        }

        private enum HotkeyAction
        {
            Skill1,
            Skill2,
            TacticalSkill1,
            TacticalSkill2,
            Wait,
            CycleUnit,
            EndTurn,
            QuickSave,
            QuickLoad
        }

        private static bool TryGetPointerScreenPosition(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                screenPos = mouse.position.ReadValue();
                return true;
            }

            screenPos = Vector2.zero;
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            screenPos = UnityEngine.Input.mousePosition;
            return true;
#else
            screenPos = Vector2.zero;
            return false;
#endif
        }

        private static bool WasLeftMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        private static bool WasRightMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetMouseButtonDown(1);
#else
            return false;
#endif
        }

        private static bool WasEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private static bool WasHelpKeyPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(KeyCode.H);
#else
            return false;
#endif
        }

        private static bool WasKeyPressedThisFrame(HotkeyAction action)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return false;
            }

            switch (action)
            {
                case HotkeyAction.Skill1:
                    return kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
                case HotkeyAction.Skill2:
                    return kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
                case HotkeyAction.TacticalSkill1:
                    return kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame;
                case HotkeyAction.TacticalSkill2:
                    return kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame;
                case HotkeyAction.Wait:
                    return kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
                case HotkeyAction.CycleUnit:
                    return kb.tabKey.wasPressedThisFrame;
                case HotkeyAction.EndTurn:
                    return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                case HotkeyAction.QuickSave:
                    return kb.f5Key.wasPressedThisFrame;
                case HotkeyAction.QuickLoad:
                    return kb.f9Key.wasPressedThisFrame;
                default:
                    return false;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            switch (action)
            {
                case HotkeyAction.Skill1:
                    return UnityEngine.Input.GetKeyDown(KeyCode.Alpha1) || UnityEngine.Input.GetKeyDown(KeyCode.Keypad1);
                case HotkeyAction.Skill2:
                    return UnityEngine.Input.GetKeyDown(KeyCode.Alpha2) || UnityEngine.Input.GetKeyDown(KeyCode.Keypad2);
                case HotkeyAction.TacticalSkill1:
                    return UnityEngine.Input.GetKeyDown(KeyCode.Alpha3) || UnityEngine.Input.GetKeyDown(KeyCode.Keypad3);
                case HotkeyAction.TacticalSkill2:
                    return UnityEngine.Input.GetKeyDown(KeyCode.Alpha4) || UnityEngine.Input.GetKeyDown(KeyCode.Keypad4);
                case HotkeyAction.Wait:
                    return UnityEngine.Input.GetKeyDown(KeyCode.Space) || UnityEngine.Input.GetKeyDown(KeyCode.E);
                case HotkeyAction.CycleUnit:
                    return UnityEngine.Input.GetKeyDown(KeyCode.Tab);
                case HotkeyAction.EndTurn:
                    return UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter);
                case HotkeyAction.QuickSave:
                    return UnityEngine.Input.GetKeyDown(KeyCode.F5);
                case HotkeyAction.QuickLoad:
                    return UnityEngine.Input.GetKeyDown(KeyCode.F9);
                default:
                    return false;
            }
#else
            return false;
#endif
        }

        private static Vector2 ReadCameraPanAxis()
        {
            float x = 0f;
            float y = 0f;
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKey(KeyCode.A) || UnityEngine.Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.UpArrow)) y += 1f;
#endif
            return new Vector2(x, y);
        }

        private static float ReadScrollDelta()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return 0f;
            }

            return Mathf.Clamp(mouse.scroll.ReadValue().y / 120f, -2f, 2f);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.mouseScrollDelta.y;
#else
            return 0f;
#endif
        }
    }
}
