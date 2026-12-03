using System.Collections.Generic;
using UnityEngine;
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
#endif

namespace SnowRush.Controls
{
    /// <summary>Un doigt actif à l'écran (coordonnées en pixels, origine en bas à gauche).</summary>
    public struct TouchSample
    {
        public int Id;
        public Vector2 Position;
    }

    /// <summary>
    /// Lit les doigts actifs, quel que soit le système d'entrée actif dans le projet
    /// (nouveau Input System ou ancien Input Manager). En éditeur, la souris simule un doigt
    /// pour pouvoir tester les gestes sans téléphone.
    /// </summary>
    public static class TouchReader
    {
        public const int MouseTouchId = -1;

#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
        private static bool _enhancedEnabled;
#endif

        public static void Read(List<TouchSample> buffer, bool emulateWithMouse)
        {
            buffer.Clear();
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            if (!_enhancedEnabled)
            {
                EnhancedTouchSupport.Enable();
                _enhancedEnabled = true;
            }
            foreach (var t in ETouch.activeTouches)
            {
                if (t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled) continue;
                buffer.Add(new TouchSample { Id = t.touchId, Position = t.screenPosition });
            }
            if (buffer.Count == 0 && emulateWithMouse && Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                buffer.Add(new TouchSample { Id = MouseTouchId, Position = Mouse.current.position.ReadValue() });
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                var t = UnityEngine.Input.GetTouch(i);
                if (t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled) continue;
                buffer.Add(new TouchSample { Id = t.fingerId, Position = t.position });
            }
            if (buffer.Count == 0 && emulateWithMouse && UnityEngine.Input.GetMouseButton(0))
            {
                buffer.Add(new TouchSample { Id = MouseTouchId, Position = UnityEngine.Input.mousePosition });
            }
#endif
        }
    }
}
