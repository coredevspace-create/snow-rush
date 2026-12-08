using System;
using System.Collections.Generic;

namespace SnowRush.UI
{
    /// <summary>
    /// Découpe d'un texte en lignes qui tiennent dans une largeur donnée (paragraphes des menus, fenêtres de message).
    /// Le découpage mesure chaque mot : il est gardé en cache pour ne pas être refait (ni réalloué) à chaque image tant
    /// que le texte, la taille, la police et la largeur ne changent pas. Fil principal uniquement.
    /// </summary>
    public static class UiTextWrap
    {
        private const int MaxEntries = 96;

        private readonly struct Key : IEquatable<Key>
        {
            private readonly string _text;
            private readonly float _size;
            private readonly UiFont _font;
            private readonly float _width;

            public Key(string text, float size, UiFont font, float width)
            {
                _text = text;
                _size = size;
                _font = font;
                _width = width;
            }

            public bool Equals(Key other)
                => _size == other._size && _font == other._font && _width == other._width && string.Equals(_text, other._text);

            public override bool Equals(object obj) => obj is Key other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = _text.GetHashCode();
                    h = h * 31 + _size.GetHashCode();
                    h = h * 31 + (int)_font;
                    return h * 31 + _width.GetHashCode();
                }
            }
        }

        private static readonly Dictionary<Key, string[]> Cache = new Dictionary<Key, string[]>();
        private static readonly List<string> Scratch = new List<string>(8);
        private static UiCanvas _canvas;
        private static float _pixelsPerUnit;

        /// <summary>
        /// Lignes de <paramref name="text"/> (les « \n » commencent un nouveau paragraphe). Le tableau rendu est partagé :
        /// ne pas le modifier.
        /// </summary>
        public static string[] Lines(UiCanvas ui, string text, float size, UiFont font, float width)
        {
            text ??= string.Empty;
            // Les mesures dépendent de la surface (polices) et de sa taille en pixels : nouveau cache si elles changent.
            if (!ReferenceEquals(ui, _canvas) || ui.PixelsPerUnit != _pixelsPerUnit || Cache.Count >= MaxEntries)
            {
                Cache.Clear();
                _canvas = ui;
                _pixelsPerUnit = ui.PixelsPerUnit;
            }
            var key = new Key(text, size, font, width);
            if (Cache.TryGetValue(key, out var lines)) return lines;
            lines = Compute(ui, text, size, font, width);
            Cache.Add(key, lines);
            return lines;
        }

        private static string[] Compute(UiCanvas ui, string text, float size, UiFont font, float width)
        {
            Scratch.Clear();
            foreach (var paragraph in text.Split('\n'))
            {
                string line = string.Empty;
                foreach (var word in paragraph.Split(' '))
                {
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && ui.TextWidth(candidate, size, font) > width)
                    {
                        Scratch.Add(line);
                        line = word;
                    }
                    else line = candidate;
                }
                Scratch.Add(line);
            }
            return Scratch.ToArray();
        }
    }
}
