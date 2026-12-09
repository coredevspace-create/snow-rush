using System.Collections.Generic;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>Polices de l'interface (Barlow Condensed, SIL OFL 1.1, dans Resources/UI/Fonts).</summary>
    public enum UiFont
    {
        /// <summary>Black Italic : titres, chiffres du HUD, gros boutons.</summary>
        Black,
        /// <summary>ExtraBold Italic : boutons, étiquettes fortes.</summary>
        ExtraBold,
        /// <summary>Bold : textes d'information.</summary>
        Bold,
        /// <summary>SemiBold : descriptions, petits textes.</summary>
        SemiBold,
    }

    public enum UiAlign
    {
        Left,
        Center,
        Right,
    }

    /// <summary>Sons de l'interface demandés par les écrans (joués par le jeu, <c>SnowRush.Audio.GameAudio</c>).</summary>
    public enum UiSound
    {
        /// <summary>Récompense reçue (cadeau, mission, palier de la route, set).</summary>
        Reward,
        /// <summary>Compteur qui défile.</summary>
        Tick,
        /// <summary>Coffre qui s'ouvre.</summary>
        ChestOpen,
        /// <summary>Montée de niveau.</summary>
        LevelUp,
        /// <summary>Nouveau record.</summary>
        Record,
        /// <summary>« Presque ! » (record manqué de peu).</summary>
        Almost,
        /// <summary>Passage d'un écran à l'autre (rideau).</summary>
        Swipe,
        /// <summary>Mode Sans fin : nouveau niveau de difficulté (bannière « NIVEAU N »).</summary>
        SpeedUp,
    }

    /// <summary>Effet de lisibilité d'un texte posé sur la neige ou sur une image.</summary>
    public enum UiTextFx
    {
        None,
        Shadow,
        Outline,
    }

    /// <summary>Façon de remplir un rectangle avec une image.</summary>
    public enum UiFit
    {
        Stretch,
        /// <summary>Image entière, proportions gardées.</summary>
        Contain,
        /// <summary>Rectangle rempli, proportions gardées, débord rogné.</summary>
        Cover,
    }

    /// <summary>État d'un bouton pour l'image en cours.</summary>
    public struct UiButton
    {
        /// <summary>Le doigt vient d'être relâché sur le bouton : action.</summary>
        public bool Clicked;
        /// <summary>Le doigt est posé sur le bouton (retour visuel, bouton maintenu).</summary>
        public bool Pressed;
        /// <summary>Le doigt vient de se poser sur le bouton (cette image).</summary>
        public bool Down;
    }

    /// <summary>État d'une zone qu'on fait glisser au doigt (aperçu 3D qu'on fait tourner) pour l'image en cours.</summary>
    public struct UiDrag
    {
        /// <summary>Un doigt tient la zone.</summary>
        public bool Active;
        /// <summary>Le doigt vient de se poser sur la zone (cette image).</summary>
        public bool Began;
        /// <summary>Le doigt vient de se lever (cette image).</summary>
        public bool Ended;
        /// <summary>Déplacement du doigt depuis l'image précédente (unités virtuelles) ; nul quand deux doigts pincent.</summary>
        public Vector2 Delta;
        /// <summary>Position du premier doigt (unités virtuelles).</summary>
        public Vector2 Position;
        /// <summary>Doigts posés sur la zone (0, 1 ou 2).</summary>
        public int Fingers;
        /// <summary>
        /// Pincement depuis l'image précédente : écart entre les deux doigts divisé par l'écart précédent (1 : aucun ;
        /// plus de 1 : les doigts s'écartent).
        /// </summary>
        public float Pinch;
    }

    /// <summary>Un doigt (ou la souris) vu par l'interface, en unités virtuelles (origine en haut à gauche).</summary>
    public struct UiPointer
    {
        public int Id;
        public Vector2 Position;
        /// <summary>Posé à cette image.</summary>
        public bool Began;
        /// <summary>Levé à cette image (dernière position connue).</summary>
        public bool Ended;
    }

    /// <summary>
    /// Surface de dessin de l'interface, en mode immédiat : chaque image, les écrans redessinent tout et
    /// lisent leurs boutons. Coordonnées virtuelles : 1080 unités de haut, largeur selon le format de l'écran,
    /// origine en haut à gauche. Dans Unity : <see cref="UguiCanvas"/> (Canvas uGUI) ou <see cref="ImguiCanvas"/> (secours) ; une implémentation
    /// d'enregistrement sert à prévisualiser les écrans hors de Unity.
    /// </summary>
    public abstract class UiCanvas
    {
        public const float VirtualHeight = 1080f;

        /// <summary>Largeur virtuelle de l'écran.</summary>
        public float W { get; protected set; } = 1920f;
        public float H => VirtualHeight;
        /// <summary>Zone sûre (encoches, coins arrondis), en unités virtuelles.</summary>
        public Rect Safe { get; protected set; } = new Rect(0f, 0f, 1920f, VirtualHeight);
        /// <summary>Temps réel (s), indépendant de la pause.</summary>
        public float Time { get; protected set; }
        public float DeltaTime { get; protected set; }
        /// <summary>Molette de la souris à cette image (crans ; positif : vers le haut).</summary>
        public float Scroll { get; protected set; }
        /// <summary>Position de la souris (unités virtuelles), si une souris est branchée (<see cref="HasHover"/>).</summary>
        public Vector2 Hover { get; protected set; }
        public bool HasHover { get; protected set; }
        /// <summary>Touche retour (Android) ou Échap pressée à cette image (ignorée sous une fenêtre).</summary>
        public bool BackPressed
        {
            get => _backPressed && InputEnabled;
            protected set => _backPressed = value;
        }

        private bool _backPressed;
        /// <summary>Faux : les boutons ne réagissent pas (écran recouvert par une fenêtre).</summary>
        public bool InputEnabled { get; set; } = true;
        /// <summary>Pixels d'écran par unité virtuelle.</summary>
        public float PixelsPerUnit { get; protected set; } = 1f;

        /// <summary>Convertit une position d'écran (pixels, origine en bas à gauche) en unités virtuelles.</summary>
        public Vector2 FromScreen(Vector2 pixels)
            => new Vector2(pixels.x / PixelsPerUnit, VirtualHeight - pixels.y / PixelsPerUnit);

        protected readonly List<UiPointer> Pointers = new List<UiPointer>(8);
        private readonly Dictionary<string, int> _captures = new Dictionary<string, int>();
        private readonly HashSet<int> _capturedPointers = new HashSet<int>();
        /// <summary>Doigts posés et levés dans la même image, déjà pris par un bouton : pas de second clic dessous.</summary>
        private readonly HashSet<int> _tappedPointers = new HashSet<int>();
        private readonly HashSet<string> _seenButtons = new HashSet<string>();
        private readonly Dictionary<string, Vector2> _dragLast = new Dictionary<string, Vector2>();
        /// <summary>Second doigt d'une zone qu'on fait glisser (pincement) et écart des deux doigts à l'image précédente.</summary>
        private readonly Dictionary<string, int> _dragSecond = new Dictionary<string, int>();
        private readonly Dictionary<string, float> _pinchLast = new Dictionary<string, float>();
        private readonly List<string> _stale = new List<string>(4); // réutilisée : rien d'alloué à chaque image

        // ------------------------------------------------------------------ Dessin

        /// <summary>Rectangle plein, coins arrondis.</summary>
        public abstract void Fill(Rect r, Color color, float radius = 0f);

        /// <summary>Contour d'un rectangle (épaisseur vers l'intérieur), coins arrondis.</summary>
        public abstract void Border(Rect r, Color color, float width, float radius = 0f);

        /// <summary>Image de Resources/UI (ex. « coin », « Icons/ico_pause »), teintée.</summary>
        public abstract void Image(Rect r, string texture, Color tint, UiFit fit = UiFit.Stretch, float radius = 0f);

        public abstract void Text(Rect r, string text, float size, Color color, UiFont font = UiFont.ExtraBold,
                                  UiAlign align = UiAlign.Left, UiTextFx fx = UiTextFx.None);

        /// <summary>Largeur d'un texte d'une ligne (unités virtuelles).</summary>
        public abstract float TextWidth(string text, float size, UiFont font = UiFont.ExtraBold);

        /// <summary>Tourne tout ce qui est dessiné ensuite autour de <paramref name="pivot"/> (degrés, sens horaire).</summary>
        public abstract void PushRotation(float degrees, Vector2 pivot);

        public abstract void PopRotation();

        /// <summary>Appelé pour chaque bouton dessiné (ex. : empêcher le doigt de piloter le rider sous un bouton).</summary>
        protected virtual void OnButtonDrawn(string id, Rect r) { }

        // ------------------------------------------------------------------ Image

        /// <summary>Début d'image : les implémentations remplissent les doigts puis appellent cette méthode.</summary>
        protected void BeginFrameInput()
        {
            // Libère les boutons qui n'ont pas été dessinés à l'image précédente (écran changé).
            _stale.Clear();
            foreach (var pair in _captures)
                if (!_seenButtons.Contains(pair.Key)) _stale.Add(pair.Key);
            for (int i = 0; i < _stale.Count; i++) Release(_stale[i]);
            _stale.Clear();
            _seenButtons.Clear();
            _tappedPointers.Clear();
        }

        // ------------------------------------------------------------------ Boutons

        /// <summary>Un bouton vient d'être touché (son de clic). Pas pour les boutons <c>silent</c>.</summary>
        public static event System.Action ButtonClicked;

        /// <summary>Un écran demande un son (récompense, compteur, record...) ; hauteur : 1 = son d'origine.</summary>
        public static event System.Action<UiSound, float> SoundRequested;

        /// <summary>Joue un son d'interface (sans effet hors du jeu : aperçus, tests).</summary>
        public static void PlaySound(UiSound sound, float pitch = 1f) => SoundRequested?.Invoke(sound, pitch);

        /// <summary>
        /// Bouton tactile : réagit quand le doigt se lève sur le bouton après s'y être posé (glisser hors du bouton annule).
        /// Plusieurs doigts sont gérés : on peut appuyer sur pause pendant qu'un autre doigt dirige.
        /// <paramref name="silent"/> : pas de son de clic (bouton de jeu, comme celui des figures).
        /// </summary>
        public UiButton Button(string id, Rect r, bool interactable = true, bool silent = false)
        {
            var state = new UiButton();
            _seenButtons.Add(id);
            OnButtonDrawn(id, r);
            if (!interactable || !InputEnabled)
            {
                Release(id);
                return state;
            }

            if (_captures.TryGetValue(id, out int pointerId))
            {
                if (TryGetPointer(pointerId, out var p))
                {
                    bool inside = Inflate(r, 40f).Contains(p.Position);
                    state.Pressed = inside && !p.Ended;
                    if (p.Ended)
                    {
                        state.Clicked = inside;
                        Release(id);
                        if (inside && !silent) ButtonClicked?.Invoke();
                    }
                }
                else Release(id);
                return state;
            }

            foreach (var p in Pointers)
            {
                if (!p.Began || _capturedPointers.Contains(p.Id) || _tappedPointers.Contains(p.Id) || !r.Contains(p.Position)) continue;
                state.Down = true;
                if (p.Ended)
                {
                    state.Clicked = true; // appui et relâchement dans la même image (clic très bref)
                    _tappedPointers.Add(p.Id); // un bouton posé dessous (carte autour du bouton) ne clique pas aussi
                    if (!silent) ButtonClicked?.Invoke();
                    break;
                }
                _captures[id] = p.Id;
                _capturedPointers.Add(p.Id);
                state.Pressed = true;
                break;
            }
            return state;
        }

        /// <summary>
        /// Zone qu'on fait glisser au doigt : le doigt posé dedans la garde jusqu'à ce qu'il se lève, même s'il en sort.
        /// Un second doigt posé sur la zone pendant ce temps pince (<see cref="UiDrag.Pinch"/>).
        /// À appeler après les boutons posés sur la même zone : un doigt déjà pris par un bouton ne la fait pas glisser.
        /// </summary>
        public UiDrag Drag(string id, Rect r)
        {
            var state = new UiDrag { Pinch = 1f };
            _seenButtons.Add(id);
            OnButtonDrawn(id, r);
            if (!InputEnabled)
            {
                Release(id);
                return state;
            }

            if (_captures.TryGetValue(id, out int pointerId))
            {
                if (TryGetPointer(pointerId, out var p))
                {
                    if (_dragLast.TryGetValue(id, out var last)) state.Delta = p.Position - last;
                    _dragLast[id] = p.Position;
                    state.Position = p.Position;
                    state.Active = !p.Ended;
                    state.Fingers = p.Ended ? 0 : 1;
                    if (p.Ended)
                    {
                        state.Ended = true;
                        Release(id);
                    }
                    else TrackSecondFinger(id, r, p, ref state);
                }
                else Release(id);
                return state;
            }

            foreach (var p in Pointers)
            {
                if (!p.Began || _capturedPointers.Contains(p.Id) || _tappedPointers.Contains(p.Id) || !r.Contains(p.Position)) continue;
                if (p.Ended)
                {
                    // Toucher très bref (posé et levé dans la même image) : un appui sans glisser (double toucher).
                    state.Began = state.Ended = true;
                    state.Position = p.Position;
                    _tappedPointers.Add(p.Id);
                    break;
                }
                _captures[id] = p.Id;
                _capturedPointers.Add(p.Id);
                _dragLast[id] = p.Position;
                state.Position = p.Position;
                state.Active = state.Began = true;
                state.Fingers = 1;
                break;
            }
            return state;
        }

        /// <summary>Second doigt d'une zone qu'on fait glisser : pris s'il se pose sur la zone, puis mesure du pincement.</summary>
        private void TrackSecondFinger(string id, Rect r, UiPointer first, ref UiDrag state)
        {
            if (_dragSecond.TryGetValue(id, out int secondId))
            {
                if (TryGetPointer(secondId, out var second) && !second.Ended)
                {
                    float distance = Vector2.Distance(first.Position, second.Position);
                    if (_pinchLast.TryGetValue(id, out float before) && before > 1f) state.Pinch = distance / before;
                    _pinchLast[id] = distance;
                    state.Fingers = 2;
                    state.Delta = Vector2.zero; // à deux doigts, on pince : le premier doigt ne fait pas tourner
                    return;
                }
                _capturedPointers.Remove(secondId);
                _dragSecond.Remove(id);
                _pinchLast.Remove(id);
                return;
            }
            foreach (var q in Pointers)
            {
                if (!q.Began || q.Ended || q.Id == first.Id || _capturedPointers.Contains(q.Id) || !Inflate(r, 60f).Contains(q.Position)) continue;
                _dragSecond[id] = q.Id;
                _capturedPointers.Add(q.Id);
                _pinchLast[id] = Vector2.Distance(first.Position, q.Position);
                state.Fingers = 2;
                state.Delta = Vector2.zero;
                break;
            }
        }

        private void Release(string id)
        {
            if (_captures.TryGetValue(id, out int pointerId)) _capturedPointers.Remove(pointerId);
            if (_dragSecond.TryGetValue(id, out int secondId)) _capturedPointers.Remove(secondId);
            _captures.Remove(id);
            _dragLast.Remove(id);
            _dragSecond.Remove(id);
            _pinchLast.Remove(id);
        }

        private bool TryGetPointer(int id, out UiPointer pointer)
        {
            foreach (var p in Pointers)
            {
                if (p.Id != id) continue;
                pointer = p;
                return true;
            }
            pointer = default;
            return false;
        }

        // ------------------------------------------------------------------ Aides géométriques

        public static Rect Inflate(Rect r, float d) => new Rect(r.x - d, r.y - d, r.width + 2f * d, r.height + 2f * d);

        public static Rect Inset(Rect r, float d) => Inflate(r, -d);

        /// <summary>Rectangle de taille donnée centré sur <paramref name="center"/>.</summary>
        public static Rect Centered(Vector2 center, float width, float height)
            => new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);

        /// <summary>Agrandit un rectangle autour de son centre (animation « pop »).</summary>
        public static Rect Scale(Rect r, float s) => Centered(r.center, r.width * s, r.height * s);

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        /// <summary>
        /// Colonnes d'une grille de <paramref name="count"/> cases de proportions <paramref name="aspect"/> (hauteur sur
        /// largeur) : les plus grandes cases qui tiennent dans <paramref name="area"/>, entre <paramref name="minColumns"/>
        /// et <paramref name="maxColumns"/> colonnes (peu d'objets : grandes cases). <paramref name="cell"/> : taille des cases.
        /// </summary>
        public static int Grid(int count, Vector2 area, float aspect, float gap, int minColumns, int maxColumns, out Vector2 cell)
        {
            count = Mathf.Max(1, count);
            int columns = Mathf.Max(1, minColumns);
            for (; columns < maxColumns; columns++)
            {
                float w = (area.x - (columns - 1) * gap) / columns;
                int r = (count + columns - 1) / columns;
                if (r * w * aspect + (r - 1) * gap <= area.y + 0.5f) break;
            }
            float width = (area.x - (columns - 1) * gap) / columns;
            int rows = (count + columns - 1) / columns;
            cell = new Vector2(width, Mathf.Min(width * aspect, (area.y - (rows - 1) * gap) / rows));
            return columns;
        }
    }
}
