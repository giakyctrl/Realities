using System;
using UnityEngine;
#if UNITY_6000_5_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Realities.Unity.InputHandling
{
#if UNITY_6000_5_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public static partial class RealitiesInput
    {
        private static bool _legacyInputBlocked = false;

        public static bool IsInputBackendMismatchDetected
        {
            get { return _legacyInputBlocked && !HasActiveInputSystemDevice(); }
        }

        public static bool HasActiveInputSystemDevice()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            return Mouse.current != null || Keyboard.current != null;
#else
            return false;
#endif
        }

        public static Vector2 GetMousePosition()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.position.ReadValue();
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.mousePosition;
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return Vector2.zero;
        }

        public static bool WasLeftMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.leftButton.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetMouseButtonDown(0);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static bool WasRightMousePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.rightButton.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetMouseButtonDown(1);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static bool IsRightMouseHeld()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.rightButton.isPressed;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetMouseButton(1);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static Vector2 GetMouseLookDelta()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.delta.ReadValue() * 0.08f;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return Vector2.zero;
        }

        public static float GetMouseScrollY()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.scroll.ReadValue().y;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.mouseScrollDelta.y;
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return 0f;
        }

        public static Vector2 GetMoveAxes()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                var x = 0f;
                var y = 0f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    x += 1f;
                }

                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    x -= 1f;
                }

                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    y += 1f;
                }

                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    y -= 1f;
                }

                return new Vector2(x, y);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return new Vector2(
                        Input.GetAxisRaw("Horizontal"),
                        Input.GetAxisRaw("Vertical")
                    );
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return Vector2.zero;
        }

        public static bool WasStandUpKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                return keyboard.sKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.Tab);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static bool WasSitKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                return keyboard.eKey.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetKeyDown(KeyCode.E);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static bool WasTabPressed()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                return keyboard.tabKey.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetKeyDown(KeyCode.Tab);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static bool WasEscapePressed()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                return keyboard.escapeKey.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetKeyDown(KeyCode.Escape);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static bool WasRulesTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                return keyboard.hKey.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetKeyDown(KeyCode.H);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static bool WasPrimaryActionKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                return keyboard.spaceKey.wasPressedThisFrame
                    || keyboard.enterKey.wasPressedThisFrame
                    || keyboard.numpadEnterKey.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetKeyDown(KeyCode.Space)
                        || Input.GetKeyDown(KeyCode.Return)
                        || Input.GetKeyDown(KeyCode.KeypadEnter);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static bool WasTogglePositionKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                return keyboard.rKey.wasPressedThisFrame;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    return Input.GetKeyDown(KeyCode.R);
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return false;
        }

        public static int GetPressedHandCardNumber()
        {
#if ENABLE_INPUT_SYSTEM || REALITIES_HAS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame)
                {
                    return 0;
                }

                if (keyboard.digit2Key.wasPressedThisFrame)
                {
                    return 1;
                }

                if (keyboard.digit3Key.wasPressedThisFrame)
                {
                    return 2;
                }

                if (keyboard.digit4Key.wasPressedThisFrame)
                {
                    return 3;
                }

                if (keyboard.digit5Key.wasPressedThisFrame)
                {
                    return 4;
                }

                if (keyboard.digit6Key.wasPressedThisFrame)
                {
                    return 5;
                }

                if (keyboard.digit7Key.wasPressedThisFrame)
                {
                    return 6;
                }

                return -1;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (!_legacyInputBlocked)
            {
                try
                {
                    for (var i = 0; i < 7; i++)
                    {
                        if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                        {
                            return i;
                        }
                    }
                }
                catch (InvalidOperationException)
                {
                    _legacyInputBlocked = true;
                }
            }
#endif
            return -1;
        }
    }
}
