using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>Glyphe d'une police à une taille donnée, en pixels : origine sur la ligne de base, y vers le haut (comme CharacterInfo).</summary>
    public struct UiGlyph
    {
        public float MinX, MaxX, MinY, MaxY, Advance;
        public Vector2 UvBottomLeft, UvBottomRight, UvTopLeft, UvTopRight;
    }

    /// <summary>Polices vues par <see cref="UiMeshBuilder"/> (Unity : polices dynamiques ; hors Unity : atlas de test).</summary>
    public interface IUiGlyphSource
    {
        /// <summary>Place les caractères dans l'atlas. Tous les textes d'une image sont demandés avant de lire un glyphe.</summary>
        void Request(UiFont font, string text, int pixelSize);

        bool TryGetGlyph(UiFont font, char c, int pixelSize, out UiGlyph glyph);

        /// <summary>Ascendante et hauteur de ligne, en pixels, pour cette taille.</summary>
        void LineMetrics(UiFont font, int pixelSize, out float ascent, out float lineHeight);
    }

    /// <summary>Images de Resources/UI vues par <see cref="UiMeshBuilder"/>.</summary>
    public interface IUiTextureSource
    {
        /// <summary>Numéro (≥ 0) et taille en pixels d'une image ; faux si elle est introuvable.</summary>
        bool TryGetTexture(string name, out int index, out int width, out int height);
    }

    /// <summary>
    /// Triangles qui partagent une texture : une couche du Canvas, donc un appel de dessin.
    /// Positions en pixels d'écran, origine en haut à gauche, y vers le bas ; UV de Unity (v vers le haut).
    /// </summary>
    public sealed class UiMeshBatch
    {
        private const int MaxAreas = 48;

        /// <summary><see cref="UiMeshBuilder.WhiteTexture"/>, <see cref="UiMeshBuilder.FontTexture"/> ou <see cref="UiMeshBuilder.ImageTexture"/>.</summary>
        public int Texture { get; private set; }
        public readonly List<Vector2> Positions = new List<Vector2>(512);
        public readonly List<Vector2> Uvs = new List<Vector2>(512);
        public readonly List<Color32> Colors = new List<Color32>(512);
        public readonly List<int> Indices = new List<int>(768);
        /// <summary>Empreinte du contenu : la même d'une image à l'autre si rien n'a bougé (rien à renvoyer au Canvas).</summary>
        public ulong Hash { get; internal set; }
        /// <summary>Rectangle englobant (pixels).</summary>
        public Rect Bounds { get; private set; }

        // Zones couvertes, pour savoir si un nouvel élément peut passer sous ce lot sans changer l'ordre visible.
        private readonly List<Rect> _areas = new List<Rect>(MaxAreas);

        internal void Reset(int texture)
        {
            Texture = texture;
            Positions.Clear();
            Uvs.Clear();
            Colors.Clear();
            Indices.Clear();
            _areas.Clear();
            Bounds = default;
            Hash = 0;
        }

        internal void Append(List<Vector2> positions, List<Vector2> uvs, List<Color32> colors, List<int> indices, Rect bounds)
        {
            int offset = Positions.Count;
            Positions.AddRange(positions);
            Uvs.AddRange(uvs);
            Colors.AddRange(colors);
            for (int i = 0; i < indices.Count; i++) Indices.Add(indices[i] + offset);
            Bounds = _areas.Count == 0 ? bounds : Union(Bounds, bounds);
            if (_areas.Count < MaxAreas) _areas.Add(bounds);
            else _areas[_areas.Count - 1] = Union(_areas[_areas.Count - 1], bounds);
        }

        internal bool Overlaps(Rect r)
        {
            if (!Intersects(Bounds, r)) return false;
            foreach (var area in _areas)
                if (Intersects(area, r)) return true;
            return false;
        }

        internal static bool Intersects(Rect a, Rect b)
            => a.x < b.x + b.width && b.x < a.x + a.width && a.y < b.y + b.height && b.y < a.y + a.height;

        internal static Rect Union(Rect a, Rect b)
        {
            float x0 = Mathf.Min(a.x, b.x), y0 = Mathf.Min(a.y, b.y);
            return new Rect(x0, y0, Mathf.Max(a.x + a.width, b.x + b.width) - x0, Mathf.Max(a.y + a.height, b.y + b.height) - y0);
        }
    }

    /// <summary>
    /// Transforme les ordres de dessin de <see cref="UiCanvas"/> en maillages pour le Canvas uGUI (<see cref="UguiCanvas"/>).
    /// Code pur (sans moteur) : la même géométrie est rendue hors de Unity pour vérifier les écrans.
    /// <list type="bullet">
    /// <item>Rectangles arrondis et contours : vrais polygones, avec un liseré d'un pixel qui adoucit les bords
    /// (coins arrondis et éléments tournés) ; les rectangles droits restent nets.</item>
    /// <item>Textes : un quadrilatère par lettre, pris dans l'atlas de la police à la taille exacte en pixels et calé sur
    /// les pixels (net) ; contour et ombre comme l'ancien rendu.</item>
    /// <item>Lots : un élément rejoint le dernier lot de même texture s'il ne chevauche rien de dessiné entre-temps ;
    /// l'ordre visible est gardé, avec peu d'appels de dessin.</item>
    /// </list>
    /// Les ordres sont enregistrés pendant l'image puis construits d'un bloc (<see cref="Build"/>) : tous les caractères
    /// sont demandés à l'atlas avant de lire le moindre glyphe.
    /// </summary>
    public sealed class UiMeshBuilder
    {
        public const int WhiteTexture = 0;
        private const int FirstFontTexture = 1;
        private const int FontCount = 4;
        private const int FirstImageTexture = FirstFontTexture + FontCount;
        /// <summary>Sommets maximum par lot (index 16 bits).</summary>
        public const int MaxVerticesPerBatch = 60000;
        /// <summary>Largeur du liseré d'anticrénelage (pixels).</summary>
        private const float Feather = 1f;
        public const int MinFontPixels = 4;
        public const int MaxFontPixels = 500;

        private static readonly Vector2[] OutlineDirections =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
            new Vector2(0.7f, 0.7f), new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f), new Vector2(-0.7f, -0.7f),
        };

        public static int FontTexture(UiFont font) => FirstFontTexture + (int)font;
        public static int ImageTexture(int index) => FirstImageTexture + index;

        public static bool IsFontTexture(int texture, out UiFont font)
        {
            font = (UiFont)(texture - FirstFontTexture);
            return texture >= FirstFontTexture && texture < FirstImageTexture;
        }

        public static bool IsImageTexture(int texture, out int index)
        {
            index = texture - FirstImageTexture;
            return texture >= FirstImageTexture;
        }

        private enum Kind : byte
        {
            Fill,
            Border,
            Image,
            Text,
        }

        private struct Command
        {
            public Kind Kind;
            public Rect Rect;
            public Color Color;
            public float Radius;
            public float Width;
            public int Texture;
            public int TextureWidth;
            public int TextureHeight;
            public UiFit Fit;
            public string Text;
            public float Size;
            public int PixelSize;
            public UiFont Font;
            public UiAlign Align;
            public UiTextFx Fx;
            public Affine Matrix;
        }

        /// <summary>Transformation affine 2D en pixels (y vers le bas) : x' = A x + B y + C, y' = D x + E y + F.</summary>
        private struct Affine
        {
            public float A, B, C, D, E, F;

            public static Affine Identity => new Affine { A = 1f, E = 1f };

            public bool IsIdentity => A == 1f && B == 0f && C == 0f && D == 0f && E == 1f && F == 0f;

            public Vector2 Apply(Vector2 p) => new Vector2(A * p.x + B * p.y + C, D * p.x + E * p.y + F);

            /// <summary>Rotation autour d'un pivot, sens horaire à l'écran (comme GUIUtility.RotateAroundPivot).</summary>
            public static Affine Rotation(float degrees, Vector2 pivot)
            {
                float rad = degrees * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
                return new Affine
                {
                    A = cos, B = -sin, C = pivot.x - cos * pivot.x + sin * pivot.y,
                    D = sin, E = cos, F = pivot.y - sin * pivot.x - cos * pivot.y,
                };
            }

            /// <summary><paramref name="first"/> puis <paramref name="then"/>.</summary>
            public static Affine Compose(Affine first, Affine then)
                => new Affine
                {
                    A = then.A * first.A + then.B * first.D,
                    B = then.A * first.B + then.B * first.E,
                    C = then.A * first.C + then.B * first.F + then.C,
                    D = then.D * first.A + then.E * first.D,
                    E = then.D * first.B + then.E * first.E,
                    F = then.D * first.C + then.E * first.F + then.F,
                };
        }

        private readonly IUiGlyphSource _glyphs;
        private readonly IUiTextureSource _textures;
        private readonly List<Command> _commands = new List<Command>(256);
        private readonly Stack<Affine> _matrices = new Stack<Affine>();
        private readonly List<UiMeshBatch> _batches = new List<UiMeshBatch>();
        private readonly Dictionary<int, (float[] cos, float[] sin)> _circles = new Dictionary<int, (float[], float[])>();
        private Affine _matrix = Affine.Identity;
        private int _batchCount;

        // Géométrie de l'élément en cours, avant de rejoindre un lot.
        private readonly List<Vector2> _positions = new List<Vector2>(256);
        private readonly List<Vector2> _uvs = new List<Vector2>(256);
        private readonly List<Color32> _colors = new List<Color32>(256);
        private readonly List<int> _indices = new List<int>(512);
        private readonly List<Vector2>[] _rings = { new List<Vector2>(80), new List<Vector2>(80), new List<Vector2>(80), new List<Vector2>(80) };
        private readonly List<UiGlyph> _run = new List<UiGlyph>(64);
        private Affine _current;
        private Rect _uvFrom;
        private Rect _uvTo;
        private bool _mapUv;

        public UiMeshBuilder(IUiGlyphSource glyphs, IUiTextureSource textures)
        {
            _glyphs = glyphs;
            _textures = textures;
        }

        /// <summary>Pixels d'écran par unité virtuelle, pour l'image en cours.</summary>
        public float PixelsPerUnit { get; private set; } = 1f;

        /// <summary>Convertit les couleurs en espace linéaire (projet en Linear quand le Canvas ne le fait pas).</summary>
        public bool LinearColors { get; set; }

        /// <summary>Lots construits par <see cref="Build"/> : seuls les <see cref="BatchCount"/> premiers servent.</summary>
        public IReadOnlyList<UiMeshBatch> Batches => _batches;

        public int BatchCount => _batchCount;

        public int CommandCount => _commands.Count;

        public int VertexCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _batchCount; i++) n += _batches[i].Positions.Count;
                return n;
            }
        }

        // ------------------------------------------------------------------ Enregistrement (coordonnées virtuelles)

        public void Begin(float pixelsPerUnit)
        {
            PixelsPerUnit = Mathf.Max(0.01f, pixelsPerUnit);
            _commands.Clear();
            _matrices.Clear();
            _matrix = Affine.Identity;
        }

        public void Fill(Rect r, Color color, float radius)
        {
            if (color.a <= 0.002f || r.width <= 0f || r.height <= 0f) return;
            _commands.Add(new Command { Kind = Kind.Fill, Rect = ToPixels(r), Color = color, Radius = radius * PixelsPerUnit, Matrix = _matrix });
        }

        public void Border(Rect r, Color color, float width, float radius)
        {
            if (color.a <= 0.002f || r.width <= 0f || r.height <= 0f) return;
            _commands.Add(new Command
            {
                Kind = Kind.Border, Rect = ToPixels(r), Color = color, Width = Mathf.Max(1f, width * PixelsPerUnit), Radius = radius * PixelsPerUnit,
                Matrix = _matrix,
            });
        }

        public void Image(Rect r, string texture, Color tint, UiFit fit, float radius)
        {
            if (tint.a <= 0.002f || r.width <= 0f || r.height <= 0f || string.IsNullOrEmpty(texture)) return;
            if (!_textures.TryGetTexture(texture, out int index, out int w, out int h) || w <= 0 || h <= 0) return;
            _commands.Add(new Command
            {
                Kind = Kind.Image, Rect = ToPixels(r), Color = tint, Radius = radius * PixelsPerUnit, Texture = ImageTexture(index), TextureWidth = w,
                TextureHeight = h, Fit = fit, Matrix = _matrix,
            });
        }

        public void Text(Rect r, string text, float size, Color color, UiFont font, UiAlign align, UiTextFx fx)
        {
            if (string.IsNullOrEmpty(text) || color.a <= 0.002f) return;
            _commands.Add(new Command
            {
                Kind = Kind.Text, Rect = ToPixels(r), Text = text, Size = size, PixelSize = FontPixels(size), Color = color, Font = font,
                Align = align, Fx = fx, Matrix = _matrix,
            });
        }

        /// <summary>Largeur d'un texte d'une ligne, en unités virtuelles (somme des avances à la taille réelle en pixels).</summary>
        public float TextWidth(string text, float size, UiFont font)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            int px = FontPixels(size);
            _glyphs.Request(font, text, px);
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
                if (_glyphs.TryGetGlyph(font, text[i], px, out var g)) width += g.Advance;
            return width / PixelsPerUnit;
        }

        public void PushRotation(float degrees, Vector2 pivot)
        {
            _matrices.Push(_matrix);
            _matrix = Affine.Compose(_matrix, Affine.Rotation(degrees, pivot * PixelsPerUnit));
        }

        public void PopRotation()
        {
            _matrix = _matrices.Count > 0 ? _matrices.Pop() : Affine.Identity;
        }

        /// <summary>Taille réelle d'une police en pixels (la même pour la mesure et le dessin).</summary>
        public int FontPixels(float size) => Mathf.Clamp(Mathf.RoundToInt(size * PixelsPerUnit), MinFontPixels, MaxFontPixels);

        private Rect ToPixels(Rect r)
            => new Rect(r.x * PixelsPerUnit, r.y * PixelsPerUnit, r.width * PixelsPerUnit, r.height * PixelsPerUnit);

        // ------------------------------------------------------------------ Construction

        /// <summary>Construit les lots de l'image. Peut être rappelé (ex. : atlas de police reconstruit pendant la construction).</summary>
        public void Build()
        {
            // 1. Tous les caractères de l'image dans les atlas, avant de lire un seul glyphe : si un atlas grandit, les
            //    coordonnées lues plus tôt seraient fausses.
            foreach (var c in _commands)
                if (c.Kind == Kind.Text) _glyphs.Request(c.Font, c.Text, c.PixelSize);

            // 2. Géométrie, dans l'ordre de dessin.
            _batchCount = 0;
            for (int i = 0; i < _commands.Count; i++) BuildCommand(_commands[i]);

            // 3. Empreintes, pour ne renvoyer au Canvas que ce qui a changé.
            for (int i = 0; i < _batchCount; i++) _batches[i].Hash = HashOf(_batches[i]);
        }

        private void BuildCommand(in Command c)
        {
            _positions.Clear();
            _uvs.Clear();
            _colors.Clear();
            _indices.Clear();
            _current = c.Matrix;
            _mapUv = false;
            int texture = WhiteTexture;
            switch (c.Kind)
            {
                case Kind.Fill:
                    Shape(c.Rect, c.Radius, ToColor32(c.Color));
                    break;
                case Kind.Border:
                    BorderShape(c.Rect, c.Radius, c.Width, ToColor32(c.Color));
                    break;
                case Kind.Image:
                    texture = c.Texture;
                    ImageShape(c);
                    break;
                default:
                    texture = FontTexture(c.Font);
                    TextShape(c);
                    break;
            }
            if (_positions.Count > 0) Commit(texture);
        }

        /// <summary>Range l'élément dans un lot : le dernier lot de même texture si rien de dessiné après lui ne le chevauche.</summary>
        private void Commit(int texture)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var p in _positions)
            {
                if (p.x < x0) x0 = p.x;
                if (p.x > x1) x1 = p.x;
                if (p.y < y0) y0 = p.y;
                if (p.y > y1) y1 = p.y;
            }
            var bounds = new Rect(x0, y0, x1 - x0, y1 - y0);

            int target = -1;
            for (int k = _batchCount - 1; k >= 0; k--)
            {
                var batch = _batches[k];
                if (batch.Texture == texture && batch.Positions.Count + _positions.Count <= MaxVerticesPerBatch)
                {
                    target = k;
                    break;
                }
                if (batch.Overlaps(bounds)) break;
            }
            if (target < 0)
            {
                if (_batchCount == _batches.Count) _batches.Add(new UiMeshBatch());
                target = _batchCount++;
                _batches[target].Reset(texture);
            }
            _batches[target].Append(_positions, _uvs, _colors, _indices, bounds);
        }

        // ------------------------------------------------------------------ Formes

        /// <summary>Rectangle plein (arrondi), avec liseré adouci si arrondi ou tourné.</summary>
        private void Shape(Rect r, float radius, Color32 color)
        {
            radius = Mathf.Clamp(radius, 0f, Mathf.Min(r.width, r.height) * 0.5f);
            if (radius < 0.5f && _current.IsIdentity)
            {
                // Rectangle droit : bords nets, sans joint visible entre deux rectangles qui se touchent.
                int v = _positions.Count;
                Vertex(new Vector2(r.xMin, r.yMin), color);
                Vertex(new Vector2(r.xMax, r.yMin), color);
                Vertex(new Vector2(r.xMax, r.yMax), color);
                Vertex(new Vector2(r.xMin, r.yMax), color);
                Quad(v, v + 1, v + 2, v + 3);
                return;
            }

            int segments = Segments(radius);
            if (segments == 0) radius = 0f; // coin vif (élément tourné sans arrondi)
            var inner = _rings[0];
            var outer = _rings[1];
            Outline(inner, r, radius, segments, -Feather * 0.5f);
            Outline(outer, r, radius, segments, Feather * 0.5f);
            int center = _positions.Count;
            Vertex(r.center, color);
            int first = AddRing(inner, color);
            int edge = AddRing(outer, Transparent(color));
            int n = inner.Count;
            for (int i = 0; i < n; i++)
            {
                int j = i + 1 == n ? 0 : i + 1;
                Triangle(center, first + i, first + j);
            }
            Strip(first, edge, n);
        }

        /// <summary>Contour d'épaisseur <paramref name="width"/> (pixels) vers l'intérieur.</summary>
        private void BorderShape(Rect r, float radius, float width, Color32 color)
        {
            radius = Mathf.Clamp(radius, 0f, Mathf.Min(r.width, r.height) * 0.5f);
            width = Mathf.Min(width, Mathf.Min(r.width, r.height) * 0.5f);
            if (radius < 0.5f && _current.IsIdentity)
            {
                Outline(_rings[0], r, 0f, 0, 0f);
                Outline(_rings[1], r, 0f, 0, -width);
                int a = AddRing(_rings[0], color);
                int b = AddRing(_rings[1], color);
                Strip(a, b, 4);
                return;
            }

            int segments = Segments(radius);
            if (segments == 0) radius = 0f;
            float half = Mathf.Min(Feather * 0.5f, width * 0.5f);
            Outline(_rings[0], r, radius, segments, Feather * 0.5f);
            Outline(_rings[1], r, radius, segments, -half);
            Outline(_rings[2], r, radius, segments, -width + half);
            Outline(_rings[3], r, radius, segments, -width - Feather * 0.5f);
            var clear = Transparent(color);
            int n = _rings[0].Count;
            int r0 = AddRing(_rings[0], clear);
            int r1 = AddRing(_rings[1], color);
            Strip(r0, r1, n);
            int r2 = r1;
            if (width > Feather)
            {
                r2 = AddRing(_rings[2], color);
                Strip(r1, r2, n);
            }
            int r3 = AddRing(_rings[3], clear);
            Strip(r2, r3, n);
        }

        private void ImageShape(in Command c)
        {
            var r = c.Rect;
            var uv = new Rect(0f, 0f, 1f, 1f);
            float texAspect = c.TextureWidth / (float)c.TextureHeight;
            float rectAspect = r.width / r.height;
            if (c.Fit == UiFit.Contain)
            {
                if (texAspect > rectAspect)
                {
                    float h = r.width / texAspect;
                    r = new Rect(r.x, r.y + (r.height - h) * 0.5f, r.width, h);
                }
                else
                {
                    float w = r.height * texAspect;
                    r = new Rect(r.x + (r.width - w) * 0.5f, r.y, w, r.height);
                }
            }
            else if (c.Fit == UiFit.Cover)
            {
                if (texAspect > rectAspect)
                {
                    float uw = rectAspect / texAspect;
                    uv = new Rect((1f - uw) * 0.5f, 0f, uw, 1f);
                }
                else
                {
                    float vh = texAspect / rectAspect;
                    uv = new Rect(0f, (1f - vh) * 0.5f, 1f, vh);
                }
            }
            // UV calculées depuis la position (avant rotation) : le haut du rectangle prend le haut de l'image.
            _mapUv = true;
            _uvFrom = r;
            _uvTo = uv;
            Shape(r, c.Radius, ToColor32(c.Color));
        }

        private void TextShape(in Command c)
        {
            int px = c.PixelSize;
            _run.Clear();
            float width = 0f;
            string s = c.Text;
            for (int i = 0; i < s.Length; i++)
            {
                if (!_glyphs.TryGetGlyph(c.Font, s[i], px, out var g)) continue;
                _run.Add(g);
                width += g.Advance;
            }
            if (_run.Count == 0) return;

            _glyphs.LineMetrics(c.Font, px, out float ascent, out float lineHeight);
            var r = c.Rect;
            float x = c.Align == UiAlign.Left ? r.x : c.Align == UiAlign.Center ? r.x + (r.width - width) * 0.5f : r.xMax - width;
            float baseline = r.y + (r.height - lineHeight) * 0.5f + ascent;
            if (_current.IsIdentity)
            {
                // Lettres calées sur les pixels : un texel de l'atlas par pixel d'écran, texte net.
                x = Mathf.Round(x);
                baseline = Mathf.Round(baseline);
            }

            float alpha = c.Color.a;
            if (c.Fx == UiTextFx.Outline)
            {
                float o = Mathf.Max(1.5f, c.Size * 0.055f * PixelsPerUnit);
                var outline = ToColor32(new Color(0.02f, 0.06f, 0.15f, alpha * 0.92f));
                foreach (var d in OutlineDirections) Glyphs(x + d.x * o, baseline + d.y * o, outline);
            }
            else if (c.Fx == UiTextFx.Shadow)
            {
                float o = Mathf.Max(1.5f, c.Size * 0.06f * PixelsPerUnit);
                Glyphs(x + o * 0.3f, baseline + o, ToColor32(new Color(0f, 0.02f, 0.08f, alpha * 0.55f)));
            }
            Glyphs(x, baseline, ToColor32(c.Color));
        }

        private void Glyphs(float x, float baseline, Color32 color)
        {
            float pen = x;
            foreach (var g in _run)
            {
                if (g.MaxX > g.MinX && g.MaxY > g.MinY)
                {
                    int v = _positions.Count;
                    Vertex(new Vector2(pen + g.MinX, baseline - g.MaxY), color, g.UvTopLeft);
                    Vertex(new Vector2(pen + g.MaxX, baseline - g.MaxY), color, g.UvTopRight);
                    Vertex(new Vector2(pen + g.MaxX, baseline - g.MinY), color, g.UvBottomRight);
                    Vertex(new Vector2(pen + g.MinX, baseline - g.MinY), color, g.UvBottomLeft);
                    Quad(v, v + 1, v + 2, v + 3);
                }
                pen += g.Advance;
            }
        }

        // ------------------------------------------------------------------ Outils

        /// <summary>Segments par coin : assez pour que l'écart à l'arc reste sous le dixième de pixel.</summary>
        private static int Segments(float radius) => radius < 0.5f ? 0 : Mathf.Clamp(Mathf.CeilToInt(radius / 4f) + 1, 2, 16);

        /// <summary>
        /// Contour d'un rectangle arrondi décalé de <paramref name="offset"/> pixels (positif vers l'extérieur), sens horaire
        /// à l'écran : 4 coins de <paramref name="segments"/>+1 points, les mêmes pour tous les décalages (anneaux appariés).
        /// Un coin vif le reste ; un rayon plus petit que le décalage vers l'intérieur devient un coin vif.
        /// </summary>
        private void Outline(List<Vector2> points, Rect r, float radius, int segments, float offset)
        {
            points.Clear();
            float x0 = r.xMin - offset, y0 = r.yMin - offset, x1 = r.xMax + offset, y1 = r.yMax + offset;
            if (x1 < x0) x0 = x1 = (x0 + x1) * 0.5f;
            if (y1 < y0) y0 = y1 = (y0 + y1) * 0.5f;
            float rad = radius > 0f ? Mathf.Max(0f, radius + offset) : 0f;
            rad = Mathf.Min(rad, Mathf.Min(x1 - x0, y1 - y0) * 0.5f);
            var (cos, sin) = Circle(segments);
            // Angles en y vers le bas : 180° = gauche, 270° = haut, 0° = droite, 90° = bas.
            Corner(points, x0 + rad, y0 + rad, rad, 2 * segments, segments, cos, sin);
            Corner(points, x1 - rad, y0 + rad, rad, 3 * segments, segments, cos, sin);
            Corner(points, x1 - rad, y1 - rad, rad, 0, segments, cos, sin);
            Corner(points, x0 + rad, y1 - rad, rad, segments, segments, cos, sin);
        }

        private static void Corner(List<Vector2> points, float cx, float cy, float rad, int start, int segments, float[] cos, float[] sin)
        {
            for (int i = 0; i <= segments; i++)
            {
                int k = start + i;
                points.Add(new Vector2(cx + cos[k] * rad, cy + sin[k] * rad));
            }
        }

        /// <summary>Cosinus et sinus d'un tour complet par pas de 90°/segments (mis en cache).</summary>
        private (float[] cos, float[] sin) Circle(int segments)
        {
            if (_circles.TryGetValue(segments, out var table)) return table;
            int steps = Mathf.Max(1, segments);
            int count = 4 * steps + 1;
            var cos = new float[count];
            var sin = new float[count];
            for (int k = 0; k < count; k++)
            {
                float a = k * (Mathf.PI * 0.5f / steps);
                cos[k] = Mathf.Cos(a);
                sin[k] = Mathf.Sin(a);
            }
            table = (cos, sin);
            _circles[segments] = table;
            return table;
        }

        private int AddRing(List<Vector2> ring, Color32 color)
        {
            int first = _positions.Count;
            foreach (var p in ring) Vertex(p, color);
            return first;
        }

        /// <summary>Bande de triangles entre deux anneaux appariés de <paramref name="n"/> points.</summary>
        private void Strip(int a, int b, int n)
        {
            for (int i = 0; i < n; i++)
            {
                int j = i + 1 == n ? 0 : i + 1;
                Quad(a + i, b + i, b + j, a + j);
            }
        }

        private void Vertex(Vector2 p, Color32 color)
        {
            Vector2 uv = default;
            if (_mapUv)
            {
                uv = new Vector2(_uvTo.x + (p.x - _uvFrom.x) / _uvFrom.width * _uvTo.width,
                                 _uvTo.y + _uvTo.height - (p.y - _uvFrom.y) / _uvFrom.height * _uvTo.height);
            }
            Vertex(p, color, uv);
        }

        private void Vertex(Vector2 p, Color32 color, Vector2 uv)
        {
            _positions.Add(_current.Apply(p));
            _uvs.Add(uv);
            _colors.Add(color);
        }

        private void Triangle(int a, int b, int c)
        {
            _indices.Add(a);
            _indices.Add(b);
            _indices.Add(c);
        }

        private void Quad(int a, int b, int c, int d)
        {
            Triangle(a, b, c);
            Triangle(c, d, a);
        }

        private static Color32 Transparent(Color32 c) => new Color32(c.r, c.g, c.b, 0);

        private Color32 ToColor32(Color c)
        {
            float r = c.r, g = c.g, b = c.b;
            if (LinearColors)
            {
                r = ToLinear(r);
                g = ToLinear(g);
                b = ToLinear(b);
            }
            return new Color32(To8(r), To8(g), To8(b), To8(c.a));
        }

        private static float ToLinear(float c)
            => c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);

        private static byte To8(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);

        private static ulong HashOf(UiMeshBatch b)
        {
            ulong h = 14695981039346656037UL;
            h = Mix(h, (uint)b.Texture);
            h = Mix(h, (uint)b.Positions.Count);
            h = Mix(h, (uint)b.Indices.Count);
            foreach (var p in b.Positions)
            {
                h = Mix(h, Bits(p.x));
                h = Mix(h, Bits(p.y));
            }
            foreach (var uv in b.Uvs)
            {
                h = Mix(h, Bits(uv.x));
                h = Mix(h, Bits(uv.y));
            }
            foreach (var c in b.Colors) h = Mix(h, (uint)(c.r | c.g << 8 | c.b << 16 | c.a << 24));
            return h;
        }

        private static ulong Mix(ulong h, uint v) => (h ^ v) * 1099511628211UL;

        private static uint Bits(float f) => unchecked((uint)BitConverter.SingleToInt32Bits(f));
    }
}
