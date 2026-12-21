using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Zak
{
    public enum KeyAxis { Horizontal, Vertical }

    /// <summary>
    /// Un seul doigt (ou la souris) : appui, maintien, relâchement et position à l'écran (y vers le haut).
    /// Marche avec l'ancien Input Manager ou le nouveau Input System, selon le réglage du projet.
    /// </summary>
    public static class PointerInput
    {
        public static void Read(out bool down, out bool held, out bool up, out Vector2 pos)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                pos = t.position;
                down = t.phase == TouchPhase.Began;
                up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                held = !down && !up;
                return;
            }
            pos = Input.mousePosition;
            down = Input.GetMouseButtonDown(0);
            up = Input.GetMouseButtonUp(0);
            held = Input.GetMouseButton(0) && !down;
#elif ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasReleasedThisFrame))
            {
                var p = ts.primaryTouch;
                pos = p.position.ReadValue();
                down = p.press.wasPressedThisFrame;
                up = p.press.wasReleasedThisFrame;
                held = p.press.isPressed && !down;
                return;
            }
            var m = Mouse.current;
            if (m == null) { pos = Vector2.zero; down = held = up = false; return; }
            pos = m.position.ReadValue();
            down = m.leftButton.wasPressedThisFrame;
            up = m.leftButton.wasReleasedThisFrame;
            held = m.leftButton.isPressed && !down;
#else
            pos = Vector2.zero; down = held = up = false;
#endif
        }

        /// <summary>Flèches du clavier : -1, 0 ou 1.</summary>
        public static float Axis(KeyAxis a)
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (a == KeyAxis.Horizontal) return (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            return (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
#elif ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return 0f;
            if (a == KeyAxis.Horizontal) return (k.rightArrowKey.isPressed ? 1f : 0f) - (k.leftArrowKey.isPressed ? 1f : 0f);
            return (k.upArrowKey.isPressed ? 1f : 0f) - (k.downArrowKey.isPressed ? 1f : 0f);
#else
            return 0f;
#endif
        }

        /// <summary>Espace ou Entrée pour relancer.</summary>
        public static bool Restart()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#elif ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame);
#else
            return false;
#endif
        }
    }
}
