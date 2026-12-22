using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Sleepwalk.Core
{
    /// <summary>
    /// The ONE place that reads the keyboard and mouse.
    /// Works with the new Input System package or the old Input Manager.
    ///
    /// Controls:
    /// WASD / Arrows = Move
    /// Shift = Run
    /// C / Ctrl = Crouch
    /// Space = Jump
    /// E = Interact
    /// Esc = Pause
    /// F5 = Return from dream (debug)
    /// F6 = Reroll castle (debug)
    /// F7 = Change/debug area (debug)
    /// </summary>
    public static class GameInput
    {
        /// <summary>
        /// x = strafe (right +), y = forward (+).
        /// Length is never more than 1.
        /// </summary>
        public static Vector2 Move()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            if (k == null)
                return Vector2.zero;

            bool right = k.dKey.isPressed || k.rightArrowKey.isPressed;
            bool left = k.aKey.isPressed || k.leftArrowKey.isPressed;
            bool fwd = k.wKey.isPressed || k.upArrowKey.isPressed;
            bool back = k.sKey.isPressed || k.downArrowKey.isPressed;
#else
            bool right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            bool left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            bool fwd = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            bool back = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
#endif

            Vector2 v = new Vector2(
                Axis(right, left),
                Axis(fwd, back)
            );

            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        /// <summary>
        /// Mouse movement this frame in pixels.
        /// x = right +, y = UP +.
        /// </summary>
        public static Vector2 LookPixels()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse m = Mouse.current;

            return m == null
                ? Vector2.zero
                : m.delta.ReadValue();
#else
            // Old Input Manager "Mouse X/Y" are scaled by 0.1 by default,
            // so undo that to get approximately pixel movement.
            return new Vector2(
                Input.GetAxisRaw("Mouse X"),
                Input.GetAxisRaw("Mouse Y")
            ) * 10f;
#endif
        }

        public static bool SprintHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            return k != null &&
                   (k.leftShiftKey.isPressed ||
                    k.rightShiftKey.isPressed);
#else
            return Input.GetKey(KeyCode.LeftShift) ||
                   Input.GetKey(KeyCode.RightShift);
#endif
        }

        public static bool CrouchHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            return k != null &&
                   (k.cKey.isPressed ||
                    k.leftCtrlKey.isPressed);
#else
            return Input.GetKey(KeyCode.C) ||
                   Input.GetKey(KeyCode.LeftControl);
#endif
        }

        public static bool JumpHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            return k != null &&
                   k.spaceKey.isPressed;
#else
            return Input.GetKey(KeyCode.Space);
#endif
        }

        public static bool InteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            return k != null &&
                   k.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        public static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            return k != null &&
                   k.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        /// <summary>
        /// F5 - wake up / return from the dream.
        /// Testing only.
        /// </summary>
        public static bool DebugReturnPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            return k != null &&
                   k.f5Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F5);
#endif
        }

        /// <summary>
        /// F6 - build a brand new castle.
        /// Testing only.
        /// </summary>
        public static bool DebugRerollPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            return k != null &&
                   k.f6Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F6);
#endif
        }

        /// <summary>
        /// F7 - debug/change area.
        /// Testing only.
        /// </summary>
        public static bool DebugAreaPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            return k != null &&
                   k.f7Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F7);
#endif
        }

        static float Axis(bool positive, bool negative)
        {
            return (positive ? 1f : 0f) -
                   (negative ? 1f : 0f);
        }
    }
}