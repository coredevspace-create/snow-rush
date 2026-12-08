using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SnowRush.UI
{
    /// <summary>
    /// Rendu de l'interface par le système uGUI de Unity : un Canvas « Screen Space - Overlay » dont les couches
    /// (CanvasRenderer) reçoivent les maillages construits par <see cref="UiMeshBuilder"/>. Les écrans restent en mode
    /// immédiat (ils décrivent l'image et lisent leurs boutons) ; seules les couches qui ont changé sont renvoyées au
    /// Canvas, et chaque couche est un seul appel de dessin. Pas d'OnGUI : rien n'est recalculé par l'IMGUI.
    /// </summary>
    public sealed class UguiCanvas : UnityUiCanvas, IDisposable
    {
        private sealed class Layer
        {
            public GameObject GameObject;
            public CanvasRenderer Renderer;
            public bool HasMesh;
            public ulong Hash;
            public Texture Texture;
        }

        private readonly UnityUiFonts _fonts = new UnityUiFonts();
        private readonly UnityUiTextures _textures = new UnityUiTextures();
        private readonly UiMeshBuilder _builder;
        private readonly List<Layer> _layers = new List<Layer>();
        private readonly List<Vector3> _vertices = new List<Vector3>(2048);
        private readonly GameObject _root;
        private readonly Mesh _mesh;
        private readonly Material _material;
        private bool _disposed;

        /// <summary>Crée le Canvas sous <paramref name="parent"/> (détruit avec lui).</summary>
        public UguiCanvas(Transform parent, int sortingOrder = 100)
        {
            _builder = new UiMeshBuilder(_fonts, _textures);
            _root = new GameObject("Interface (uGUI)", typeof(RectTransform));
            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0) _root.layer = uiLayer;
            _root.transform.SetParent(parent, false);
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.pixelPerfect = false;
            // Projet en espace linéaire : les couleurs des sommets sont des couleurs « écran » (comme avec l'IMGUI). Le shader
            // de l'UI les convertit si le Canvas le permet (Unity 2022.2 et plus), sinon on les convertit ici.
            if (QualitySettings.activeColorSpace == ColorSpace.Linear && !KeepVertexColorsInGamma(canvas)) _builder.LinearColors = true;
            _material = Canvas.GetDefaultCanvasMaterial();
            _mesh = new Mesh { name = "Interface SnowRush" };
            _mesh.MarkDynamic();
        }

        /// <summary>Canvas.vertexColorAlwaysGammaSpace (Unity 2022.2+), lu par réflexion pour compiler avec toutes les versions.</summary>
        private static bool KeepVertexColorsInGamma(Canvas canvas)
        {
            var property = typeof(Canvas).GetProperty("vertexColorAlwaysGammaSpace");
            if (property == null || !property.CanWrite || property.PropertyType != typeof(bool)) return false;
            try
            {
                property.SetValue(canvas, true);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Appels de dessin de la dernière image (une couche = un appel).</summary>
        public int DrawCalls => _builder.BatchCount;

        /// <summary>Sommets de la dernière image.</summary>
        public int Vertices => _builder.VertexCount;

        /// <summary>Couches renvoyées au Canvas à la dernière image (0 si l'écran n'a pas bougé).</summary>
        public int Uploads { get; private set; }

        /// <summary>Début de l'image, après <see cref="UnityUiCanvas.SampleInput"/> (dans LateUpdate).</summary>
        public void BeginFrame()
        {
            _builder.Begin(PixelsPerUnit);
        }

        /// <summary>Fin de l'image : construit les maillages et met à jour les couches du Canvas.</summary>
        public void EndFrame()
        {
            if (_disposed) return;
            _fonts.TextureRebuilt = false;
            _builder.Build();
            if (_fonts.TextureRebuilt)
            {
                // Un atlas de police a grandi pendant la construction : on relit les glyphes (tous les caractères y sont).
                _fonts.TextureRebuilt = false;
                _builder.Build();
            }

            Uploads = 0;
            var batches = _builder.Batches;
            int count = _builder.BatchCount;
            for (int i = 0; i < count; i++)
            {
                var batch = batches[i];
                var layer = i < _layers.Count ? _layers[i] : AddLayer();
                var texture = TextureOf(batch.Texture);
                if (layer.HasMesh && layer.Hash == batch.Hash && layer.Texture == texture) continue;

                _vertices.Clear();
                foreach (var p in batch.Positions) _vertices.Add(new Vector3(p.x, -p.y, 0f));
                _mesh.Clear();
                _mesh.SetVertices(_vertices);
                _mesh.SetUVs(0, batch.Uvs);
                _mesh.SetColors(batch.Colors);
                _mesh.SetTriangles(batch.Indices, 0);
                layer.Renderer.SetMesh(_mesh);
                if (!layer.HasMesh || layer.Texture != texture)
                {
                    layer.Renderer.materialCount = 1;
                    layer.Renderer.SetMaterial(_material, 0);
                    layer.Renderer.SetTexture(texture);
                }
                layer.HasMesh = true;
                layer.Hash = batch.Hash;
                layer.Texture = texture;
                Uploads++;
            }
            for (int i = count; i < _layers.Count; i++)
            {
                var layer = _layers[i];
                if (!layer.HasMesh) continue;
                layer.Renderer.Clear();
                layer.HasMesh = false;
                layer.Texture = null;
            }
        }

        private Layer AddLayer()
        {
            var go = new GameObject("Couche " + _layers.Count, typeof(RectTransform));
            go.layer = _root.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(_root.transform, false);
            // Toute la surface du Canvas, origine en haut à gauche : un sommet (x, -y) est à x pixels du bord gauche et
            // y pixels du haut.
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var layer = new Layer { GameObject = go, Renderer = go.AddComponent<CanvasRenderer>() };
            _layers.Add(layer);
            return layer;
        }

        private Texture TextureOf(int key)
        {
            if (UiMeshBuilder.IsFontTexture(key, out var font)) return _fonts.Texture(font);
            if (UiMeshBuilder.IsImageTexture(key, out int index)) return _textures.Get(index);
            return Texture2D.whiteTexture;
        }

        // ------------------------------------------------------------------ UiCanvas

        public override void Fill(Rect r, Color color, float radius = 0f) => _builder.Fill(r, color, radius);

        public override void Border(Rect r, Color color, float width, float radius = 0f) => _builder.Border(r, color, width, radius);

        public override void Image(Rect r, string texture, Color tint, UiFit fit = UiFit.Stretch, float radius = 0f)
            => _builder.Image(r, texture, tint, fit, radius);

        public override void Text(Rect r, string text, float size, Color color, UiFont font = UiFont.ExtraBold, UiAlign align = UiAlign.Left,
                                  UiTextFx fx = UiTextFx.None)
            => _builder.Text(r, text, size, color, font, align, fx);

        public override float TextWidth(string text, float size, UiFont font = UiFont.ExtraBold)
        {
            // Mesure possible avant BeginFrame (première image) : on suit la taille d'écran du moment.
            return _builder.TextWidth(text, size, font);
        }

        public override void PushRotation(float degrees, Vector2 pivot) => _builder.PushRotation(degrees, pivot);

        public override void PopRotation() => _builder.PopRotation();

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _fonts.Dispose();
            if (_root != null) Object.Destroy(_root);
            if (_mesh != null) Object.Destroy(_mesh);
        }
    }

    /// <summary>Polices dynamiques de l'interface pour <see cref="UiMeshBuilder"/> (atlas gérés par Unity).</summary>
    internal sealed class UnityUiFonts : IUiGlyphSource, IDisposable
    {
        private readonly Font[] _fonts = new Font[UnityUiCanvas.FontFiles.Length];
        private bool _loaded;

        /// <summary>Vrai si un atlas de nos polices a été reconstruit (les coordonnées lues avant sont périmées).</summary>
        public bool TextureRebuilt { get; set; }

        public UnityUiFonts()
        {
            Font.textureRebuilt += OnTextureRebuilt;
        }

        public void Dispose()
        {
            Font.textureRebuilt -= OnTextureRebuilt;
        }

        private void OnTextureRebuilt(Font font)
        {
            if (Array.IndexOf(_fonts, font) >= 0) TextureRebuilt = true;
        }

        private Font Get(UiFont font)
        {
            if (!_loaded)
            {
                _loaded = true;
                Font any = null;
                for (int i = 0; i < _fonts.Length; i++)
                {
                    _fonts[i] = Resources.Load<Font>(UnityUiCanvas.FontFiles[i]);
                    if (_fonts[i] == null) Debug.LogWarning("[SnowRush] Police introuvable : Resources/" + UnityUiCanvas.FontFiles[i]);
                    else if (any == null) any = _fonts[i];
                }
                for (int i = 0; i < _fonts.Length; i++)
                    if (_fonts[i] == null) _fonts[i] = any;
            }
            int index = (int)font;
            return index >= 0 && index < _fonts.Length ? _fonts[index] : null;
        }

        public Texture Texture(UiFont font)
        {
            var f = Get(font);
            return f != null && f.material != null ? f.material.mainTexture : null;
        }

        public void Request(UiFont font, string text, int pixelSize)
        {
            var f = Get(font);
            if (f != null) f.RequestCharactersInTexture(text, pixelSize, FontStyle.Normal);
        }

        public bool TryGetGlyph(UiFont font, char c, int pixelSize, out UiGlyph glyph)
        {
            var f = Get(font);
            if (f == null || !f.GetCharacterInfo(c, out CharacterInfo info, pixelSize, FontStyle.Normal))
            {
                glyph = default;
                return false;
            }
            glyph = new UiGlyph
            {
                MinX = info.minX, MaxX = info.maxX, MinY = info.minY, MaxY = info.maxY, Advance = info.advance,
                UvBottomLeft = info.uvBottomLeft, UvBottomRight = info.uvBottomRight, UvTopLeft = info.uvTopLeft, UvTopRight = info.uvTopRight,
            };
            return true;
        }

        public void LineMetrics(UiFont font, int pixelSize, out float ascent, out float lineHeight)
        {
            // Barlow Condensed : ascendante 1 em, hauteur de ligne 1,2 em (table hhea). On prend les valeurs de Unity si
            // elles sont plausibles.
            ascent = pixelSize;
            lineHeight = pixelSize * 1.2f;
            var f = Get(font);
            if (f == null || f.fontSize <= 0) return;
            float em = pixelSize / (float)f.fontSize;
            float a = f.ascent * em, h = f.lineHeight * em;
            if (a > pixelSize * 0.5f && a < pixelSize * 1.5f && h > pixelSize * 0.8f && h < pixelSize * 2f)
            {
                ascent = a;
                lineHeight = h;
            }
        }
    }

    /// <summary>Images de Resources/UI pour <see cref="UiMeshBuilder"/>, chargées une fois.</summary>
    internal sealed class UnityUiTextures : IUiTextureSource
    {
        private readonly Dictionary<string, int> _indices = new Dictionary<string, int>();
        private readonly List<Texture2D> _textures = new List<Texture2D>();

        public bool TryGetTexture(string name, out int index, out int width, out int height)
        {
            if (!_indices.TryGetValue(name, out index))
            {
                var tex = Resources.Load<Texture2D>("UI/" + name);
                if (tex == null)
                {
                    Debug.LogWarning("[SnowRush] Image d'interface introuvable : Resources/UI/" + name);
                    index = -1;
                }
                else
                {
                    index = _textures.Count;
                    _textures.Add(tex);
                }
                _indices[name] = index;
            }
            if (index < 0)
            {
                width = height = 0;
                return false;
            }
            var t = _textures[index];
            width = t.width;
            height = t.height;
            return true;
        }

        public Texture2D Get(int index) => index >= 0 && index < _textures.Count ? _textures[index] : null;
    }
}
