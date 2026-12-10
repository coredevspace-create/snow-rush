using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// PLAN DES PISTES : toutes les cartes tracées sur la montagne, comme le plan d'une station : couleur du niveau (verte,
    /// bleue, rouge, noire), numéro au départ, étoiles gagnées sous le numéro. Les pistes générées y ont leur vrai tracé
    /// vu du ciel (les virages de la piste en jeu, élargis pour se lire) ; ALPES, faite à la main, a un tracé dessiné.
    /// La piste touchée s'éclaire (un point la descend) et sa fiche s'affiche à droite : niveau, étoiles et ce qu'elles
    /// demandent, records, mode, CHOISIR et JOUER. GRAND SOMMET, en préparation, reste en pointillés avec un cadenas.
    /// </summary>
    public sealed class PisteMapScreen
    {
        /// <summary>Image de la montagne (Resources/UI) et ses proportions (largeur / hauteur).</summary>
        private const string MountainImage = "map_peak";
        private const float ImageAspect = 1344f / 756f;
        /// <summary>Proportions les plus étroites du plan : plus étroit, l'image rognée couperait des pistes.</summary>
        private const float NarrowestAspect = 1.62f;
        /// <summary>Points de chaque tracé.</summary>
        private const int PathPoints = 25;
        private const float LegendHeight = 70f;
        /// <summary>Durée d'une descente du point qui parcourt la piste choisie (s).</summary>
        private const float RiderLoop = 7f;

        private sealed class Run
        {
            public MapId Map;
            public int Number;
            /// <summary>Départ et arrivée sur l'image (0..1) d'une piste générée.</summary>
            public Vector2 Start, End;
            /// <summary>Écarts latéraux du vrai tracé, grossis d'autant ; le signe choisit le côté du premier virage.</summary>
            public float Lateral;
            /// <summary>Tracé dessiné (piste faite à la main, piste en préparation) : points de passage sur l'image.</summary>
            public Vector2[] Hand;
            /// <summary>Points du tracé sur l'image (0..1), calculés une fois.</summary>
            public Vector2[] Path;
            public string Id, IdA, IdB, IdC;
        }

        private static readonly Run[] Runs =
        {
            new Run { Map = MapId.Marmottes, Number = 1, Start = new Vector2(0.865f, 0.41f), End = new Vector2(0.735f, 0.905f), Lateral = 1.3f },
            new Run { Map = MapId.Foret, Number = 2, Start = new Vector2(0.125f, 0.335f), End = new Vector2(0.285f, 0.93f), Lateral = 4f },
            new Run { Map = MapId.GrandLacet, Number = 3, Start = new Vector2(0.575f, 0.295f), End = new Vector2(0.635f, 0.915f), Lateral = -1.3f },
            new Run
            {
                Map = MapId.Alpes, Number = 4,
                Hand = new[]
                {
                    new Vector2(0.235f, 0.325f), new Vector2(0.215f, 0.45f), new Vector2(0.235f, 0.6f), new Vector2(0.27f, 0.75f),
                    new Vector2(0.355f, 0.94f),
                },
            },
            new Run { Map = MapId.Nuit, Number = 5, Start = new Vector2(0.765f, 0.43f), End = new Vector2(0.675f, 0.92f), Lateral = -4f },
            new Run { Map = MapId.CombeSapins, Number = 6, Start = new Vector2(0.335f, 0.355f), End = new Vector2(0.43f, 0.935f), Lateral = 1.3f },
            new Run { Map = MapId.LeMur, Number = 7, Start = new Vector2(0.46f, 0.28f), End = new Vector2(0.53f, 0.935f), Lateral = -1.3f },
            new Run
            {
                Map = MapId.GrandSommet, Number = 8,
                Hand = new[] { new Vector2(0.398f, 0.13f), new Vector2(0.405f, 0.19f), new Vector2(0.428f, 0.25f) },
            },
        };

        private static bool _built;

        private MapId _focus = MapId.Alpes;
        private float _focusTime;
        private MapId _parFor = (MapId)(-1);
        private string _parText;
        private readonly Vector2[] _points = new Vector2[PathPoints];
        private readonly float[] _lengths = new float[PathPoints];

        /// <summary>Ouverture de la page : la piste choisie est mise en avant.</summary>
        public void Open(IGameSession s)
        {
            _focus = s.Map;
            _focusTime = 0f;
        }

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            BuildPaths();
            var safe = ui.Safe;
            var profile = s.Profile;
            _focusTime += ui.DeltaTime;
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.8f));
            if (UiKit.Header(ui, "PLAN DES PISTES", UiFormat.Concat("ÉTOILES ", UiFormat.Ratio(profile.TotalStars, PisteStars.MaxTotal))))
                fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, profile), s);

            float appear = Ease(Mathf.Clamp01(fe.PageTime / 0.35f));
            float top = safe.y + 140f, bottom = safe.yMax - 34f;
            float left = safe.x + UiKit.Margin, right = safe.xMax - UiKit.Margin;
            float detailW = Mathf.Clamp(safe.width * 0.3f, 500f, 600f);
            var detail = new Rect(right - detailW + 60f * (1f - appear), top, detailW, bottom - top);
            var area = new Rect(left, top, detail.x - 28f - left, bottom - top - LegendHeight - 14f);
            float aspect = Mathf.Clamp(area.width / area.height, NarrowestAspect, ImageAspect);
            float mw = Mathf.Min(area.width, area.height * aspect), mh = mw / aspect;
            // Écran étroit (4:3) : le plan et sa légende se centrent en hauteur, face à la fiche.
            float spare = Mathf.Max(0f, area.height - mh) * 0.5f;
            var map = new Rect(area.x + (area.width - mw) * 0.5f, area.y + spare + 30f * (1f - appear), mw, mh);

            DrawPlan(ui, s, fe, map, profile);
            DrawLegend(ui, new Rect(map.x, map.yMax + 14f, map.width, LegendHeight), profile);
            DrawDetail(ui, s, fe, detail, MapCatalog.Get(_focus), RunOf(_focus), profile);
        }

        // ------------------------------------------------------------------ Plan

        private void DrawPlan(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, PlayerProfile profile)
        {
            ui.Fill(new Rect(r.x, r.y + 10f, r.width, r.height), new Color(0f, 0.01f, 0.05f, 0.35f), 30f);
            ui.Image(r, MountainImage, Color.white, UiFit.Cover, 30f);
            // Voile léger : les couleurs des pistes ressortent sur la neige.
            ui.Fill(r, new Color(0.02f, 0.05f, 0.14f, 0.22f), 30f);
            ui.Border(r, new Color(1f, 1f, 1f, 0.3f), 3f, 30f);

            // L'image remplit le plan, rognée au centre (comme UiFit.Cover) : même placement pour les tracés.
            float iw, ih;
            if (r.width / r.height > ImageAspect)
            {
                iw = r.width;
                ih = iw / ImageAspect;
            }
            else
            {
                ih = r.height;
                iw = ih * ImageAspect;
            }
            var image = new Rect(r.center.x - iw * 0.5f, r.center.y - ih * 0.5f, iw, ih);
            float k = Mathf.Clamp(r.height / 760f, 0.6f, 1.2f);

            // Tracés : d'abord les contours blancs, puis les couleurs (la piste choisie par-dessus tout).
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Runs.Length; i++)
                    if (Runs[i].Map != _focus) DrawRun(ui, Runs[i], image, k, fe.PageTime, i, pass, false);
            var focused = RunOf(_focus);
            if (focused != null)
            {
                int index = System.Array.IndexOf(Runs, focused);
                DrawRun(ui, focused, image, k, fe.PageTime, index, 0, true);
                DrawRun(ui, focused, image, k, fe.PageTime, index, 1, true);
                DrawRider(ui, focused, image, k);
            }

            // Départs : numéro (cadenas pour la piste en préparation) et étoiles gagnées ; la piste choisie en dernier.
            for (int i = 0; i < Runs.Length; i++)
                if (Runs[i] != focused) DrawStart(ui, s, fe, Runs[i], image, k, profile, false, fe.PageTime - i * 0.05f);
            if (focused != null) DrawStart(ui, s, fe, focused, image, k, profile, true, fe.PageTime);
        }

        private void DrawRun(UiCanvas ui, Run run, Rect image, float k, float time, int index, int pass, bool focused)
        {
            var def = MapCatalog.Get(run.Map);
            int n = ToScreen(run, image);
            // À l'ouverture, les pistes se dessinent de haut en bas, l'une après l'autre.
            float drawn = Ease(Mathf.Clamp01((time - 0.1f - index * 0.06f) / 0.55f)) * (n - 1);
            if (drawn <= 0f) return;
            bool locked = !def.Available;
            float width = (focused ? 13f : locked ? 5f : 8f) * k;
            float outline = (focused ? 9f : locked ? 4f : 5f) * k;
            Color color;
            if (pass == 0) color = locked ? new Color(0.02f, 0.05f, 0.13f, 1f) : focused ? Color.white : new Color(0.88f, 0.92f, 0.98f);
            else if (locked) color = new Color(0.62f, 0.67f, 0.76f);
            else color = focused ? UiTheme.LevelColor(def.Level) : Color.Lerp(UiTheme.LevelColor(def.Level), new Color(0.72f, 0.78f, 0.88f), 0.25f);
            float w = pass == 0 ? width + outline : width;
            float dash = 8f * k, period = dash + 16f * k, along = 0f;

            for (int i = 0; i < n - 1; i++)
            {
                if (i >= drawn) break;
                var a = _points[i];
                var b = i + 1 > drawn ? Vector2.Lerp(_points[i], _points[i + 1], drawn - i) : _points[i + 1];
                if (!locked)
                {
                    Segment(ui, a, b, w, color);
                    continue;
                }
                // Pointillés : piste en préparation.
                float length = Vector2.Distance(a, b), from = 0f;
                while (from < length)
                {
                    float phase = (along + from) % period;
                    if (phase < dash)
                    {
                        float to = Mathf.Min(length, from + dash - phase);
                        Segment(ui, Vector2.Lerp(a, b, from / length), Vector2.Lerp(a, b, to / length), w, color);
                        from = to;
                    }
                    else from += period - phase;
                }
                along += length;
            }
        }

        /// <summary>Un point blanc descend la piste choisie, avec sa traînée.</summary>
        private void DrawRider(UiCanvas ui, Run run, Rect image, float k)
        {
            if (!MapCatalog.Get(run.Map).Available || _focusTime < 0.6f) return;
            int n = ToScreen(run, image);
            float total = 0f;
            _lengths[0] = 0f;
            for (int i = 1; i < n; i++) _lengths[i] = total += Vector2.Distance(_points[i - 1], _points[i]);
            if (total <= 1f) return;
            float t = Mathf.Repeat((_focusTime - 0.6f) / RiderLoop, 1f);
            // Arrivée en fondu, puis il repart du haut.
            float alpha = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((1f - t) / 0.08f);
            for (int trail = 4; trail >= 0; trail--)
            {
                float d = (t - trail * 0.012f) * total;
                if (d < 0f) continue;
                var p = PointAt(n, d);
                float size = (trail == 0 ? 20f : 12f - trail * 1.6f) * k;
                float a = alpha * (trail == 0 ? 1f : 0.55f - trail * 0.1f);
                if (trail == 0) ui.Fill(UiCanvas.Centered(p, size + 8f * k, size + 8f * k), new Color(0.02f, 0.05f, 0.13f, 0.85f * a), size);
                ui.Fill(UiCanvas.Centered(p, size, size), new Color(1f, 1f, 1f, a), size * 0.5f);
            }
        }

        private Vector2 PointAt(int n, float distance)
        {
            for (int i = 1; i < n; i++)
            {
                if (_lengths[i] < distance) continue;
                float span = _lengths[i] - _lengths[i - 1];
                return Vector2.Lerp(_points[i - 1], _points[i], span > 0f ? (distance - _lengths[i - 1]) / span : 0f);
            }
            return _points[n - 1];
        }

        /// <summary>Départ d'une piste : pastille numérotée qu'on touche pour voir sa fiche, étoiles gagnées dessous.</summary>
        private void DrawStart(UiCanvas ui, IGameSession s, FrontEnd fe, Run run, Rect image, float k, PlayerProfile profile, bool focused,
                               float age)
        {
            var def = MapCatalog.Get(run.Map);
            int n = ToScreen(run, image);
            float pop = HudScreen.PopScale(Mathf.Max(0f, age - 0.15f) * 1.4f);
            if (age < 0.15f) return;
            var start = _points[0];
            float radius = (focused ? 30f : 23f) * k * pop;
            if (focused)
            {
                // Halo qui bat doucement autour du départ choisi.
                float beat = 0.5f + 0.5f * Mathf.Sin(ui.Time * 4f);
                float halo = radius * (1.9f + 0.25f * beat);
                ui.Image(UiCanvas.Centered(start, halo * 2f, halo * 2f), "glow", new Color(1f, 1f, 1f, 0.45f + 0.2f * beat), UiFit.Stretch);
            }
            ui.Fill(UiCanvas.Centered(start + new Vector2(0f, 4f * k), radius * 2f + 8f * k, radius * 2f + 8f * k),
                    new Color(0f, 0.01f, 0.05f, 0.35f), radius + 4f * k);
            ui.Fill(UiCanvas.Centered(start, radius * 2f + 8f * k, radius * 2f + 8f * k), Color.white, radius + 4f * k);
            var disc = UiCanvas.Centered(start, radius * 2f, radius * 2f);
            ui.Fill(disc, def.Available ? UiTheme.LevelColor(def.Level) : new Color(0.32f, 0.36f, 0.45f), radius);
            if (def.Available)
                ui.Text(disc, UiFormat.Number(run.Number), radius * 1.2f, Color.white, UiFont.Black, UiAlign.Center);
            else
                UiKit.Icon(ui, UiCanvas.Inset(disc, radius * 0.42f), "lock", Color.white);

            if (def.Available)
                MiniStars(ui, new Vector2(start.x, start.y + radius + 8f * k), profile.StarsFor(run.Map), 17f * k);
            else
                UiKit.Tag(ui, new Vector2(start.x + radius + 8f * k, start.y - 15f * k), "BIENTÔT", UiTheme.Orange, UiTheme.Ink, 20f * k);

            // Zones à toucher : le départ et trois points le long de la piste.
            bool tapped = ui.Button(run.Id ??= "piste_" + run.Number, UiCanvas.Centered(start, 96f * k, 96f * k)).Clicked;
            tapped |= ui.Button(run.IdA ??= run.Id + "_a", UiCanvas.Centered(_points[n * 3 / 10], 80f * k, 80f * k)).Clicked;
            tapped |= ui.Button(run.IdB ??= run.Id + "_b", UiCanvas.Centered(_points[n * 6 / 10], 80f * k, 80f * k)).Clicked;
            tapped |= ui.Button(run.IdC ??= run.Id + "_c", UiCanvas.Centered(_points[n * 9 / 10], 80f * k, 80f * k)).Clicked;
            if (!tapped) return;
            if (!def.Available)
            {
                fe.Toast(def.Name + " : piste en préparation");
                return;
            }
            if (_focus != run.Map)
            {
                _focus = run.Map;
                _focusTime = 0f;
                UiCanvas.PlaySound(UiSound.Tick, 1.2f);
            }
        }

        /// <summary>Trois petites étoiles sous un départ : dorées si gagnées.</summary>
        private static void MiniStars(UiCanvas ui, Vector2 topCenter, int stars, float size)
        {
            float gap = size * 0.12f, pad = size * 0.35f;
            float w = 3f * size + 2f * gap + 2f * pad, h = size + pad;
            var pill = new Rect(topCenter.x - w * 0.5f, topCenter.y, w, h);
            ui.Fill(pill, new Color(0.02f, 0.05f, 0.13f, 0.82f), h * 0.5f);
            for (int i = 0; i < PisteStars.Bits.Length; i++)
            {
                bool on = (stars & PisteStars.Bits[i]) != 0;
                UiKit.Icon(ui, new Rect(pill.x + pad + i * (size + gap), pill.y + pad * 0.5f, size, size), "star",
                           on ? UiTheme.Gold : new Color(1f, 1f, 1f, 0.28f));
            }
        }

        private static void Segment(UiCanvas ui, Vector2 a, Vector2 b, float width, Color color)
        {
            var d = b - a;
            float length = d.magnitude;
            var center = (a + b) * 0.5f;
            if (length < 0.5f)
            {
                ui.Fill(UiCanvas.Centered(center, width, width), color, width * 0.5f);
                return;
            }
            ui.PushRotation(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, center);
            ui.Fill(UiCanvas.Centered(center, length + width, width), color, width * 0.5f);
            ui.PopRotation();
        }

        /// <summary>Tracé d'une piste en coordonnées de l'écran (dans <see cref="_points"/>) ; renvoie le nombre de points.</summary>
        private int ToScreen(Run run, Rect image)
        {
            var path = run.Path;
            int n = Mathf.Min(path.Length, _points.Length);
            for (int i = 0; i < n; i++) _points[i] = new Vector2(image.x + path[i].x * image.width, image.y + path[i].y * image.height);
            return n;
        }

        // ------------------------------------------------------------------ Légende

        private static void DrawLegend(UiCanvas ui, Rect r, PlayerProfile profile)
        {
            UiKit.Panel(ui, r, r.height * 0.5f);
            // Étoiles gagnées en tout, à droite.
            string ratio = UiFormat.Ratio(profile.TotalStars, PisteStars.MaxTotal);
            float ratioW = ui.TextWidth(ratio, 34f, UiFont.Black);
            float starsW = 44f + 10f + ratioW;
            float sx = r.xMax - 26f - starsW;
            UiKit.Icon(ui, new Rect(sx, r.center.y - 22f, 44f, 44f), "star", UiTheme.Gold);
            ui.Text(new Rect(sx + 54f, r.y, ratioW + 10f, r.height), ratio, 34f, UiTheme.Gold, UiFont.Black);

            // Niveaux, comme sur les plans des stations ; sans les mots si la place manque.
            float room = sx - 30f - (r.x + 26f);
            float tagsW = 0f, wordsW = 0f;
            foreach (var level in PisteLevels.All)
            {
                tagsW += UiKit.LevelTagWidth(ui, level, 22f) + 22f;
                wordsW += ui.TextWidth(PisteLevels.Difficulty(level), 24f, UiFont.SemiBold) + 12f;
            }
            bool words = tagsW + wordsW <= room;
            float x = r.x + 26f;
            foreach (var level in PisteLevels.All)
            {
                x += UiKit.LevelTag(ui, new Vector2(x, r.center.y - 16.5f), level, 22f) + 10f;
                if (words)
                {
                    string word = PisteLevels.Difficulty(level);
                    ui.Text(new Rect(x, r.y, 300f, r.height), word, 24f, UiTheme.TextDim, UiFont.SemiBold);
                    x += ui.TextWidth(word, 24f, UiFont.SemiBold) + 2f;
                }
                x += 20f;
            }
        }

        // ------------------------------------------------------------------ Fiche de la piste

        private void DrawDetail(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, MapDef map, Run run, PlayerProfile profile)
        {
            UiKit.Panel(ui, r, 30f, UiTheme.PanelSolid);
            float pad = 20f, x = r.x + pad, w = r.width - 2f * pad;
            float pop = HudScreen.PopScale(_focusTime * 1.3f);

            // Image de la carte, numéro, niveau et nom.
            var image = new Rect(x, r.y + pad, w, Mathf.Min(196f, w * 0.38f));
            ui.Image(image, map.Image, Color.white, UiFit.Cover, 22f);
            ui.Image(new Rect(image.x, image.y + image.height * 0.3f, image.width, image.height * 0.7f), "grad_v",
                     new Color(0.02f, 0.05f, 0.13f, 0.94f), UiFit.Stretch, 22f);
            if (run != null)
            {
                var badge = new Vector2(image.x + 42f, image.y + 42f);
                float radius = 24f * pop;
                ui.Fill(UiCanvas.Centered(badge, radius * 2f + 8f, radius * 2f + 8f), Color.white, radius + 4f);
                ui.Fill(UiCanvas.Centered(badge, radius * 2f, radius * 2f), UiTheme.LevelColor(map.Level), radius);
                ui.Text(UiCanvas.Centered(badge, radius * 2f, radius * 2f), UiFormat.Number(run.Number), radius * 1.2f, Color.white,
                        UiFont.Black, UiAlign.Center);
            }
            float levelW = UiKit.LevelTagWidth(ui, map.Level, 24f);
            if (levelW > 0f) UiKit.LevelTag(ui, new Vector2(image.xMax - 16f - levelW, image.y + 18f), map.Level, 24f);
            if (map.ForceNight)
                UiKit.Tag(ui, new Vector2(image.xMax - 16f - levelW - 12f - (ui.TextWidth("NUIT", 22f, UiFont.Black) + 24.2f), image.y + 20f),
                          "NUIT", new Color(0.02f, 0.05f, 0.13f, 0.85f), UiTheme.Sky, 22f);
            UiKit.FitText(ui, new Rect(image.x + 20f, image.yMax - 72f, image.width - 40f, 64f), map.Name, 54f, Color.white, UiFont.Black,
                          UiAlign.Left, UiTextFx.Shadow);

            float y = image.yMax + 10f;
            ui.Text(new Rect(x, y, w, 38f), UiFormat.Upper(PisteLevels.Difficulty(map.Level)), 30f, LevelText(map.Level), UiFont.Black);
            UiKit.FitText(ui, new Rect(x, y + 36f, w, 36f), map.Info, 28f, UiTheme.TextDim, UiFont.SemiBold);
            y += 84f;

            // Étoiles de la piste et ce que chacune demande.
            int stars = profile.StarsFor(map.Id);
            ui.Text(new Rect(x, y, w, 36f), "ÉTOILES", 30f, Color.white, UiFont.Black);
            ui.Text(new Rect(x, y, w, 36f), UiFormat.Join("+", PisteStars.GemsPerStar, " gemmes par étoile neuve"), 22f, UiTheme.Gem,
                    UiFont.Bold, UiAlign.Right);
            y += 42f;
            float slotGap = 12f, slotW = (w - 2f * slotGap) / 3f, slotH = 142f;
            for (int i = 0; i < PisteStars.Bits.Length; i++)
            {
                int bit = PisteStars.Bits[i];
                var slot = new Rect(x + i * (slotW + slotGap), y, slotW, slotH);
                StarSlot(ui, slot, bit, (stars & bit) != 0, Caption(bit, map), ui.Time + i * 0.7f);
            }
            // Prochain objectif de la piste (ou la piste maîtrisée) ; en Sans fin, où se gagnent les étoiles.
            var goal = new Rect(x, y + slotH + 10f, w, 40f);
            if (s.Mode == GameMode.Endless)
                UiKit.FitText(ui, goal, "Les étoiles se gagnent en mode DESCENTE", 26f, UiTheme.TextDim, UiFont.SemiBold, UiAlign.Center);
            else if (stars == PisteStars.All)
                UiKit.FitText(ui, goal, "PISTE MAÎTRISÉE : 3 ÉTOILES !", 30f, UiTheme.Gold, UiFont.Black, UiAlign.Center);
            else
                UiKit.FitText(ui, goal, Goal(stars, map), 28f, Color.white, UiFont.Bold, UiAlign.Center);

            // Bas de la fiche, depuis le bas : JOUER et CHOISIR, le mode, les records.
            float by = r.yMax - pad - 104f;
            bool chosen = s.Map == map.Id;
            float chooseW = w * 0.38f;
            if (UiKit.Button(ui, "pistes_choose", new Rect(x, by + 8f, chooseW, 96f), chosen ? "CHOISIE" : "CHOISIR", chosen ? "check_circle" : null,
                             UiButtonStyle.Dark, !chosen, 34f))
            {
                if (s.SelectMap(map.Id))
                {
                    fe.Toast("Piste " + map.Name + " choisie");
                    fe.Back(s);
                }
                else fe.Toast(Missing(map));
            }
            float pulse = 1f + 0.025f * Mathf.Sin(ui.Time * 4f);
            var play = UiCanvas.Scale(new Rect(x + chooseW + 16f, by, w - chooseW - 16f, 104f), pulse);
            if (UiKit.Button(ui, "pistes_play", play, "JOUER", "play", UiButtonStyle.Primary, true, 56f))
            {
                if (s.SelectMap(map.Id)) s.StartRun();
                else fe.Toast(Missing(map));
            }

            float my = by - 20f - 68f;
            ModeButton(ui, s, fe, "pistes_descente", new Rect(x, my, (w - 12f) * 0.5f, 68f), GameMode.Descente, "DESCENTE", "finish");
            ModeButton(ui, s, fe, "pistes_endless", new Rect(x + (w - 12f) * 0.5f + 12f, my, (w - 12f) * 0.5f, 68f), GameMode.Endless,
                       "SANS FIN", "all_inclusive");

            float rowH = 56f, ry = my - 18f - 2f * rowH - 10f;
            int best = profile.BestScoreFor(map.Id, GameMode.Descente);
            string descente = best > 0
                ? UiFormat.Concat(UiFormat.Concat(UiFormat.Number(best), "  ·  "), UiFormat.Time(profile.BestTimeFor(map.Id)))
                : "--";
            UiKit.StatRow(ui, new Rect(x, ry, w, rowH), "trophy", "Record Descente", descente, UiTheme.Yellow);
            int bestEndless = profile.BestScoreFor(map.Id, GameMode.Endless);
            float distance = profile.BestDistanceFor(map.Id);
            string endless = bestEndless > 0 || distance > 0f
                ? UiFormat.Concat(UiFormat.Concat(UiFormat.Number(bestEndless), "  ·  "), UiFormat.Distance(distance))
                : "--";
            UiKit.StatRow(ui, new Rect(x, ry + rowH + 10f, w, rowH), "all_inclusive", "Record Sans fin", endless, UiTheme.Sky);
        }

        /// <summary>Case d'une étoile : grande étoile (dorée et brillante si gagnée), nom, ce qu'il faut faire.</summary>
        private static void StarSlot(UiCanvas ui, Rect r, int bit, bool earned, string caption, float time)
        {
            ui.Fill(r, earned ? new Color(1f, 0.82f, 0.3f, 0.12f) : new Color(1f, 1f, 1f, 0.05f), 20f);
            ui.Border(r, earned ? UiCanvas.WithAlpha(UiTheme.Gold, 0.55f) : UiTheme.Stroke, 2f, 20f);
            var center = new Vector2(r.center.x, r.y + 44f);
            if (earned)
            {
                float shine = 0.5f + 0.5f * Mathf.Sin(time * 2.2f);
                ui.Image(UiCanvas.Centered(center, 120f, 120f), "glow", new Color(1f, 0.85f, 0.35f, 0.35f + 0.2f * shine), UiFit.Stretch);
            }
            UiKit.Icon(ui, UiCanvas.Centered(center, 66f, 66f), "star", earned ? UiTheme.Gold : new Color(1f, 1f, 1f, 0.2f));
            UiKit.FitText(ui, new Rect(r.x + 6f, r.y + 80f, r.width - 12f, 30f), PisteStars.Name(bit), 25f,
                          earned ? Color.white : UiTheme.TextDim, UiFont.Black, UiAlign.Center);
            UiKit.FitText(ui, new Rect(r.x + 6f, r.y + 108f, r.width - 12f, 28f), caption, 21f, UiTheme.TextDim, UiFont.SemiBold,
                          UiAlign.Center);
        }

        private int _goalStars = -1;
        private MapId _goalMap = (MapId)(-1);
        private string _goalText;

        /// <summary>« Objectif : ... » : la première étoile qui manque.</summary>
        private string Goal(int stars, MapDef map)
        {
            if (_goalStars == stars && _goalMap == map.Id) return _goalText;
            _goalStars = stars;
            _goalMap = map.Id;
            foreach (int bit in PisteStars.Bits)
            {
                if ((stars & bit) != 0) continue;
                string caption = Caption(bit, map);
                return _goalText = "Objectif : " + char.ToLowerInvariant(caption[0]) + caption.Substring(1);
            }
            return _goalText = "";
        }

        private string Caption(int bit, MapDef map)
        {
            switch (bit)
            {
                case PisteStars.Finish: return "Finir la descente";
                case PisteStars.NoCrash: return "Aucune chute";
                default:
                    if (_parFor != map.Id)
                    {
                        _parFor = map.Id;
                        int seconds = Mathf.RoundToInt(map.ParTime);
                        _parText = "Moins de " + seconds / 60 + ":" + (seconds % 60).ToString("00");
                    }
                    return _parText;
            }
        }

        private static void ModeButton(UiCanvas ui, IGameSession s, FrontEnd fe, string id, Rect r, GameMode mode, string label, string icon)
        {
            bool active = s.Mode == mode;
            var state = ui.Button(id, r);
            ui.Fill(r, active ? UiTheme.Blue : state.Pressed ? UiTheme.PanelLight : new Color(1f, 1f, 1f, 0.06f), 20f);
            ui.Border(r, active ? new Color(1f, 1f, 1f, 0.5f) : UiTheme.Stroke, 2f, 20f);
            float tw = ui.TextWidth(label, 30f, UiFont.Black), iconW = 36f;
            float x0 = r.center.x - (iconW + 10f + tw) * 0.5f;
            UiKit.Icon(ui, new Rect(x0, r.center.y - iconW * 0.5f, iconW, iconW), icon, active ? Color.white : UiTheme.Sky);
            ui.Text(new Rect(x0 + iconW + 10f, r.y, tw + 10f, r.height), label, 30f, active ? Color.white : UiTheme.TextDim, UiFont.Black);
            if (!state.Clicked || active) return;
            if (!s.SelectMode(mode)) fe.Toast("Mode " + label + " absent de cette scène : relancez Snow Rush > Setup > 2 dans Unity");
        }

        private static string Missing(MapDef map) => "Carte " + map.Name + " absente de cette scène : relancez Snow Rush > Setup > 2 dans Unity";

        /// <summary>Couleur du mot « Facile », « Difficile »... (le noir des pistes noires ne se lirait pas sur le panneau).</summary>
        private static Color LevelText(PisteLevel level)
            => level == PisteLevel.Noire ? Color.white : Color.Lerp(UiTheme.LevelColor(level), Color.white, 0.35f);

        // ------------------------------------------------------------------ Tracés

        private static Run RunOf(MapId map)
        {
            foreach (var run in Runs)
                if (run.Map == map) return run;
            return null;
        }

        private static void BuildPaths()
        {
            if (_built) return;
            _built = true;
            foreach (var run in Runs)
                run.Path = run.Hand != null ? Smooth(run.Hand) : Traced(run);
        }

        /// <summary>
        /// Vrai tracé de la Descente vu du ciel (axe de la piste), posé entre le départ et l'arrivée du plan ; les écarts
        /// latéraux sont grossis de <see cref="Run.Lateral"/> pour que les virages se voient.
        /// </summary>
        private static Vector2[] Traced(Run run)
        {
            var map = MapCatalog.Get(run.Map);
            var config = map.CourseFor(true);
            var course = new EndlessCourse(map.Seed, config);
            float z0 = EndlessCourse.RiderStartZ;
            float z1 = config.FinishZ > z0 ? config.FinishZ : z0 + 1000f;
            float x0 = course.CenterX(z0), x1 = course.CenterX(z1);
            // Calcul dans les proportions de l'image (sinon les écarts seraient étirés en largeur).
            var a = new Vector2(run.Start.x * ImageAspect, run.Start.y);
            var b = new Vector2(run.End.x * ImageAspect, run.End.y);
            var along = b - a;
            float length = along.magnitude;
            var normal = new Vector2(-along.y, along.x) / length;
            float scale = length / (z1 - z0) * run.Lateral;
            var path = new Vector2[PathPoints];
            for (int i = 0; i < PathPoints; i++)
            {
                float t = i / (float)(PathPoints - 1);
                float z = z0 + (z1 - z0) * t;
                float lateral = (course.CenterX(z) - (x0 + (x1 - x0) * t)) * scale;
                var p = a + along * t + normal * lateral;
                path[i] = new Vector2(p.x / ImageAspect, p.y);
            }
            return path;
        }

        /// <summary>Courbe lisse (Catmull-Rom) passant par les points d'un tracé dessiné.</summary>
        private static Vector2[] Smooth(Vector2[] points)
        {
            int spans = points.Length - 1;
            int per = Mathf.Max(1, (PathPoints - 1) / spans);
            var path = new Vector2[spans * per + 1];
            for (int s = 0; s < spans; s++)
            {
                var p0 = points[Mathf.Max(s - 1, 0)];
                var p1 = points[s];
                var p2 = points[s + 1];
                var p3 = points[Mathf.Min(s + 2, points.Length - 1)];
                for (int j = 0; j < per; j++)
                {
                    float t = j / (float)per, t2 = t * t, t3 = t2 * t;
                    path[s * per + j] = 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
                }
            }
            path[path.Length - 1] = points[points.Length - 1];
            return path;
        }

        private static float Ease(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
    }
}
