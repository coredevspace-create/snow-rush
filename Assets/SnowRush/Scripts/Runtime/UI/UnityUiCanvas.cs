using System.Collections.Generic;
using SnowRush.Controls;
using UnityEngine;
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SnowRush.UI
{
    /// <summary>
    /// Partie commune des surfaces d'interface dans Unity (<see cref="UguiCanvas"/>, <see cref="ImguiCanvas"/>) : lecture des
    /// doigts avec le même lecteur que les gestes du rider (un doigt peut diriger pendant qu'un autre touche un bouton),
    /// touche retour, zone sûre, et zones des boutons retirées du pilotage.
    /// </summary>
    public abstract class UnityUiCanvas : UiCanvas
    {
        /// <summary>Polices de l'interface, dans l'ordre de <see cref="UiFont"/>.</summary>
        public static readonly string[] FontFiles =
        {
            "UI/Fonts/BarlowCondensed-BlackItalic",
            "UI/Fonts/BarlowCondensed-ExtraBoldItalic",
            "UI/Fonts/BarlowCondensed-Bold",
            "UI/Fonts/BarlowCondensed-SemiBold",
        };

        private readonly List<TouchSample> _touches = new List<TouchSample>(8);
        private readonly Dictionary<int, Vector2> _previous = new Dictionary<int, Vector2>();
        private readonly Dictionary<int, Vector2> _current = new Dictionary<int, Vector2>();

        /// <summary>Lit les doigts et la touche retour. À appeler une fois par image, dans Update.</summary>
        public void SampleInput()
        {
            Time = UnityEngine.Time.unscaledTime;
            DeltaTime = UnityEngine.Time.unscaledDeltaTime;
            PixelsPerUnit = Mathf.Max(1, Screen.height) / VirtualHeight;
            W = Screen.width / PixelsPerUnit;

            TouchReader.Read(_touches, true);
            _current.Clear();
            foreach (var t in _touches) _current[t.Id] = ToVirtual(t.Position);

            Pointers.Clear();
            foreach (var pair in _current)
                Pointers.Add(new UiPointer { Id = pair.Key, Position = pair.Value, Began = !_previous.ContainsKey(pair.Key) });
            foreach (var pair in _previous)
                if (!_current.ContainsKey(pair.Key))
                    Pointers.Add(new UiPointer { Id = pair.Key, Position = pair.Value, Ended = true });
            _previous.Clear();
            foreach (var pair in _current) _previous[pair.Key] = pair.Value;

            BackPressed = ReadBackKey();
            Scroll = ReadScroll();
            HasHover = ReadMouse(out var mouse);
            Hover = HasHover ? ToVirtual(mouse) : Vector2.zero;
            var sa = Screen.safeArea;
            Safe = new Rect(sa.x / PixelsPerUnit, (Screen.height - sa.yMax) / PixelsPerUnit, sa.width / PixelsPerUnit,
                            sa.height / PixelsPerUnit);
            BeginFrameInput();
        }

        private Vector2 ToVirtual(Vector2 pixelsBottomLeft)
            => new Vector2(pixelsBottomLeft.x / PixelsPerUnit, (Screen.height - pixelsBottomLeft.y) / PixelsPerUnit);

        private static bool ReadBackKey()
        {
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            return k != null && k.escapeKey.wasPressedThisFrame; // le bouton retour d'Android arrive comme Échap
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        /// <summary>Molette, en crans : l'Input System donne 1 par cran (réglage uniforme) ou 120 (valeur brute de Windows).</summary>
        private static float ReadScroll()
        {
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m == null) return 0f;
            float y = m.scroll.ReadValue().y;
            return Mathf.Abs(y) > 10f ? y / 120f : y;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.mouseScrollDelta.y;
#else
            return 0f;
#endif
        }

        private static bool ReadMouse(out Vector2 pixels)
        {
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            pixels = m != null ? m.position.ReadValue() : Vector2.zero;
            return m != null;
#elif ENABLE_LEGACY_INPUT_MANAGER
            pixels = Input.mousePosition;
            return Input.mousePresent;
#else
            pixels = Vector2.zero;
            return false;
#endif
        }

        protected Rect ToPixels(Rect r)
            => new Rect(r.x * PixelsPerUnit, r.y * PixelsPerUnit, r.width * PixelsPerUnit, r.height * PixelsPerUnit);

        protected override void OnButtonDrawn(string id, Rect r)
        {
            // Un doigt posé sur un bouton ne dirige pas le rider.
            UiTouchBlocker.DeclareGuiRect(id.GetHashCode(), ToPixels(r));
        }
    }
}
