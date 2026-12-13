using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sheru
{
    public enum SwipeDir { Left, Right, Up, Down }

    /// <summary>
    /// Turns raw touches into game intents.
    ///   tap / hold         -> JumpPressed (+ JumpReleased). Holding longer = higher jump (variable jump height).
    ///   second tap in air  -> JumpPressed again (the player turns it into a double jump)
    ///   swipe left/right   -> change lane, swipe down -> slide (fast-fall in the air), swipe up -> jump
    /// A touch only becomes a jump after staying still for TapIntentWindow (70 ms) or being released,
    /// so swipes never trigger accidental jumps.
    /// Keyboard (editor testing): Space/W/Up = jump (hold for higher), S/Down = slide, A/D or arrows = lanes.
    /// Works with both the legacy Input Manager and the new Input System package.
    /// </summary>
    public class InputHandler : MonoBehaviour
    {
        public event Action JumpPressed;
        public event Action JumpReleased;
        public event Action<SwipeDir> Swiped;

        enum Phase { None, Pending, Jumping, Swiped }
        Phase _phase;
        Vector2 _start;
        float _downTime;
        bool _swipedThisTouch;
        bool _wasDown;
        bool _keyJumpHeld;

        public bool Enabled = true;
        bool _wasEnabled;

        void Update()
        {
            if (!Enabled)
            {
                if (_phase == Phase.Jumping) JumpReleased?.Invoke();
                _phase = Phase.None; _wasDown = false;
                _wasEnabled = false;
                return;
            }
            if (!_wasEnabled)
            {
                // A finger that is already down (e.g. the tap on PLAY) must not become a jump.
                _wasEnabled = true;
                _wasDown = PointerDown(out _, out _);
                _phase = _wasDown ? Phase.Swiped : Phase.None;
                _keyJumpHeld = false;
            }
            HandleKeyboard();
            HandlePointer();
        }

        void HandlePointer()
        {
            bool down = PointerDown(out Vector2 pos, out int pointerId);
            if (down && !_wasDown)
            {
                _wasDown = true;
                if (IsOverUI(pointerId)) { _phase = Phase.Swiped; return; } // let UI buttons handle it
                _phase = Phase.Pending;
                _start = pos;
                _downTime = Time.unscaledTime;
                _swipedThisTouch = false;
            }
            else if (down && _wasDown)
            {
                if (_phase == Phase.Pending || _phase == Phase.Jumping)
                {
                    Vector2 delta = pos - _start;
                    if (!_swipedThisTouch && delta.magnitude >= GameConfig.SwipeMinPixels)
                    {
                        _swipedThisTouch = true;
                        var dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                            ? (delta.x > 0 ? SwipeDir.Right : SwipeDir.Left)
                            : (delta.y > 0 ? SwipeDir.Up : SwipeDir.Down);
                        if (_phase == Phase.Pending) _phase = Phase.Swiped;
                        if (dir == SwipeDir.Up && _phase == Phase.Swiped) { JumpPressed?.Invoke(); JumpReleased?.Invoke(); }
                        else if (dir != SwipeDir.Up) Swiped?.Invoke(dir);
                    }
                    else if (_phase == Phase.Pending && Time.unscaledTime - _downTime >= GameConfig.TapIntentWindow)
                    {
                        _phase = Phase.Jumping;
                        JumpPressed?.Invoke();
                    }
                }
            }
            else if (!down && _wasDown)
            {
                _wasDown = false;
                if (_phase == Phase.Pending) { JumpPressed?.Invoke(); JumpReleased?.Invoke(); }
                else if (_phase == Phase.Jumping) JumpReleased?.Invoke();
                _phase = Phase.None;
            }
        }

        void HandleKeyboard()
        {
            if (KeyDown(KeyKind.Jump)) { _keyJumpHeld = true; JumpPressed?.Invoke(); }
            if (_keyJumpHeld && !KeyHeld(KeyKind.Jump)) { _keyJumpHeld = false; JumpReleased?.Invoke(); }
            if (KeyDown(KeyKind.Down)) Swiped?.Invoke(SwipeDir.Down);
            if (KeyDown(KeyKind.Left)) Swiped?.Invoke(SwipeDir.Left);
            if (KeyDown(KeyKind.Right)) Swiped?.Invoke(SwipeDir.Right);
        }

        static bool IsOverUI(int pointerId)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            return pointerId >= 0 ? es.IsPointerOverGameObject(pointerId) : es.IsPointerOverGameObject();
        }

        // ================================================================== platform glue
        enum KeyKind { Jump, Down, Left, Right }

#if ENABLE_INPUT_SYSTEM && SHERU_INPUTSYS
        static bool PointerDown(out Vector2 pos, out int id)
        {
            id = -1;
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.isPressed)
            {
                pos = ts.primaryTouch.position.ReadValue();
                id = ts.primaryTouch.touchId.ReadValue();
                return true;
            }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed) { pos = mouse.position.ReadValue(); return true; }
            pos = default;
            return false;
        }

        static UnityEngine.InputSystem.Controls.KeyControl[] Keys(KeyKind k)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return Array.Empty<UnityEngine.InputSystem.Controls.KeyControl>();
            switch (k)
            {
                case KeyKind.Jump: return new[] { kb.spaceKey, kb.wKey, kb.upArrowKey };
                case KeyKind.Down: return new[] { kb.sKey, kb.downArrowKey };
                case KeyKind.Left: return new[] { kb.aKey, kb.leftArrowKey };
                default: return new[] { kb.dKey, kb.rightArrowKey };
            }
        }
        static bool KeyDown(KeyKind k) { foreach (var c in Keys(k)) if (c.wasPressedThisFrame) return true; return false; }
        static bool KeyHeld(KeyKind k) { foreach (var c in Keys(k)) if (c.isPressed) return true; return false; }
#else
        static bool PointerDown(out Vector2 pos, out int id)
        {
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                pos = t.position;
                id = t.fingerId;
                return t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;
            }
            id = -1;
            pos = Input.mousePosition;
            return Input.GetMouseButton(0);
        }

        static KeyCode[] Keys(KeyKind k)
        {
            switch (k)
            {
                case KeyKind.Jump: return new[] { KeyCode.Space, KeyCode.W, KeyCode.UpArrow };
                case KeyKind.Down: return new[] { KeyCode.S, KeyCode.DownArrow };
                case KeyKind.Left: return new[] { KeyCode.A, KeyCode.LeftArrow };
                default: return new[] { KeyCode.D, KeyCode.RightArrow };
            }
        }
        static bool KeyDown(KeyKind k) { foreach (var c in Keys(k)) if (Input.GetKeyDown(c)) return true; return false; }
        static bool KeyHeld(KeyKind k) { foreach (var c in Keys(k)) if (Input.GetKey(c)) return true; return false; }
#endif
    }
}
