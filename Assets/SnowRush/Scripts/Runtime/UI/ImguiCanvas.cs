using System.Collections.Generic;
using SnowRush.Controls;
using UnityEngine;
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SnowRush.UI
{
    /// <summary>
    /// <see cref="UiCanvas"/> dessiné avec l'IMGUI de Unity (OnGUI) : rectangles arrondis natifs, images de
    /// Resources/UI, polices Barlow. Les textes sont rendus à la taille réelle en pixels (nets sur tous les écrans).
    /// Les doigts sont lus avec le même lecteur que les gestes du rider : un doigt peut diriger pendant qu'un autre
    /// touche un bouton.
    /// </summary>
    public sealed class ImguiCanvas : UiCanvas
    {
        private static readonly string[] FontFiles =
        {
            "UI/Fonts/BarlowCondensed-BlackItalic",
            "UI/Fonts/BarlowCondensed-ExtraBoldItalic",
            "UI/Fonts/BarlowCondensed-Bold",
            "UI/Fonts/BarlowCondensed-SemiBold",
        };

        private static readonly Vector2[] OutlineDirections =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
            new Vector2(0.7f, 0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f), new Vector2(-0.7f, -0.7f),
        };

        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly GUIStyle[] _styles = new GUIStyle[4];
        private readonly Stack<Matrix4x4> _matrices = new Stack<Matrix4x4>();
        private readonly List<TouchSample> _touches = new List<TouchSample>(8);
        private readonly Dictionary<int, Vector2> _previous = new Dictionary<int, Vector2>();
        private readonly Dictionary<int, Vector2> _current = new Dictionary<int, Vector2>();
        private readonly GUIContent _content = new GUIContent();
        private bool _stylesReady;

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

        /// <summary>Début du dessin, dans OnGUI (événement Repaint).</summary>
        public void BeginDraw()
        {
            if (!_stylesReady) CreateStyles();
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;
            _matrices.Clear();
        }

        private void CreateStyles()
        {
            _stylesReady = true;
            for (int i = 0; i < _styles.Length; i++)
            {
                var font = Resources.Load<Font>(FontFiles[i]);
                if (font == null) Debug.LogWarning("[SnowRush] Police introuvable : Resources/" + FontFiles[i]);
                _styles[i] = new GUIStyle
                {
                    font = font != null ? font : GUI.skin.label.font,
                    wordWrap = false,
                    richText = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(),
                    margin = new RectOffset(),
                };
            }
        }

        private Rect ToPixels(Rect r)
            => new Rect(r.x * PixelsPerUnit, r.y * PixelsPerUnit, r.width * PixelsPerUnit, r.height * PixelsPerUnit);

        private float Radius(Rect px, float radius)
            => Mathf.Clamp(radius * PixelsPerUnit, 0f, Mathf.Min(px.width, px.height) * 0.5f);

        public override void Fill(Rect r, Color color, float radius = 0f)
        {
            if (color.a <= 0.002f || r.width <= 0f || r.height <= 0f) return;
            var px = ToPixels(r);
            GUI.DrawTexture(px, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, Radius(px, radius));
        }

        public override void Border(Rect r, Color color, float width, float radius = 0f)
        {
            if (color.a <= 0.002f || r.width <= 0f || r.height <= 0f) return;
            var px = ToPixels(r);
            GUI.DrawTexture(px, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, Mathf.Max(1f, width * PixelsPerUnit),
                            Radius(px, radius));
        }

        public override void Image(Rect r, string texture, Color tint, UiFit fit = UiFit.Stretch, float radius = 0f)
        {
            if (tint.a <= 0.002f || r.width <= 0f || r.height <= 0f) return;
            var tex = Texture(texture);
            if (tex == null) return;
            var px = ToPixels(r);
            var mode = fit == UiFit.Contain ? ScaleMode.ScaleToFit : fit == UiFit.Cover ? ScaleMode.ScaleAndCrop : ScaleMode.StretchToFill;
            GUI.DrawTexture(px, tex, mode, true, 0f, tint, 0f, Radius(px, radius));
        }

        public override void Text(Rect r, string text, float size, Color color, UiFont font = UiFont.ExtraBold,
                                  UiAlign align = UiAlign.Left, UiTextFx fx = UiTextFx.None)
        {
            if (string.IsNullOrEmpty(text) || color.a <= 0.002f) return;
            var style = Style(font, size, align);
            var px = ToPixels(r);
            _content.text = text;
            if (fx == UiTextFx.Outline)
            {
                float o = Mathf.Max(1.5f, size * 0.055f * PixelsPerUnit);
                style.normal.textColor = new Color(0.02f, 0.06f, 0.15f, color.a * 0.92f);
                foreach (var d in OutlineDirections) GUI.Label(Offset(px, d * o), _content, style);
            }
            else if (fx == UiTextFx.Shadow)
            {
                float o = Mathf.Max(1.5f, size * 0.06f * PixelsPerUnit);
                style.normal.textColor = new Color(0f, 0.02f, 0.08f, color.a * 0.55f);
                GUI.Label(Offset(px, new Vector2(o * 0.3f, o)), _content, style);
            }
            style.normal.textColor = color;
            GUI.Label(px, _content, style);
        }

        public override float TextWidth(string text, float size, UiFont font = UiFont.ExtraBold)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            if (!_stylesReady) CreateStyles();
            _content.text = text;
            return Style(font, size, UiAlign.Left).CalcSize(_content).x / PixelsPerUnit;
        }

        public override void PushRotation(float degrees, Vector2 pivot)
        {
            _matrices.Push(GUI.matrix);
            GUIUtility.RotateAroundPivot(degrees, pivot * PixelsPerUnit);
        }

        public override void PopRotation()
        {
            GUI.matrix = _matrices.Count > 0 ? _matrices.Pop() : Matrix4x4.identity;
        }

        protected override void OnButtonDrawn(string id, Rect r)
        {
            // Un doigt posé sur un bouton ne dirige pas le rider.
            UiTouchBlocker.DeclareGuiRect(id.GetHashCode(), ToPixels(r));
        }

        private GUIStyle Style(UiFont font, float size, UiAlign align)
        {
            var style = _styles[(int)font];
            style.fontSize = Mathf.Clamp(Mathf.RoundToInt(size * PixelsPerUnit), 4, 500);
            style.alignment = align == UiAlign.Left ? TextAnchor.MiddleLeft : align == UiAlign.Center ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;
            return style;
        }

        private static Rect Offset(Rect r, Vector2 d) => new Rect(r.x + d.x, r.y + d.y, r.width, r.height);

        private Texture2D Texture(string name)
        {
            if (_textures.TryGetValue(name, out var tex)) return tex;
            tex = Resources.Load<Texture2D>("UI/" + name);
            if (tex == null) Debug.LogWarning("[SnowRush] Image d'interface introuvable : Resources/UI/" + name);
            _textures[name] = tex;
            return tex;
        }
    }
}
