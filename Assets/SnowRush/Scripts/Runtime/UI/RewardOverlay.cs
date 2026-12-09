using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Plein écran de récompense, par-dessus les menus, sur le fond illustré « bg_rewards » :
    /// <list type="bullet">
    /// <item><b>coffre fermé</b> : son contenu est affiché AVANT l'ouverture ; OUVRIR (tout de suite, gratuit) ou PLUS
    /// TARD (il reste dans CADEAUX) ;</item>
    /// <item><b>ouverture</b> : le coffre tremble de plus en plus, s'ouvre dans un éclair et une gerbe de confettis,
    /// puis son contenu apparaît, les nombres défilent ;</item>
    /// <item><b>récompense simple</b> (pièces, gemmes, objet, multiplicateur d'une mission) : l'image saute, les nombres
    /// défilent.</item>
    /// </list>
    /// La récompense est déjà dans le profil (et sauvegardée) quand l'animation commence : quitter le jeu pendant
    /// l'animation ne fait rien perdre. Toucher l'écran pendant l'attente passe à la suite.
    /// </summary>
    public sealed class RewardOverlay
    {
        private enum Stage
        {
            Hidden,
            /// <summary>Coffre fermé, contenu affiché, OUVRIR / PLUS TARD.</summary>
            Preview,
            /// <summary>Le coffre tremble puis s'ouvre.</summary>
            Opening,
            /// <summary>Contenu révélé (coffre ouvert ou récompense simple).</summary>
            Reveal,
        }

        private const float ShakeTime = 0.95f;

        private Stage _stage = Stage.Hidden;
        private float _time;
        private string _title;
        private string _subtitle;
        /// <summary>Coffre montré (aperçu, ouverture) : index dans le profil pendant l'aperçu.</summary>
        private ChestData _chest;
        private int _chestIndex = -1;
        /// <summary>Ce qui a été reçu (révélation).</summary>
        private RewardGrant _grant;
        private bool _burstDone;
        /// <summary>Sons de la révélation déjà joués : tics du premier nombre qui défile, montée du multiplicateur.</summary>
        private int _ticks;
        private bool _multiplierSound;
        private readonly UiParticles _particles = new UiParticles(180);

        public bool Active => _stage != Stage.Hidden;

        /// <summary>
        /// Montre une récompense reçue. Si c'est un coffre (cadeau du jour 7…), il apparaît fermé avec son contenu, à
        /// ouvrir tout de suite ou plus tard.
        /// </summary>
        public void ShowGrant(IGameSession s, string title, RewardGrant grant, string subtitle = null)
        {
            if (grant == null) return;
            if (grant.NewChest != null)
            {
                int index = s.Profile.Chests.IndexOf(grant.NewChest);
                if (index >= 0)
                {
                    PreviewChest(s, index, title);
                    return;
                }
            }
            Begin(Stage.Reveal, title, subtitle);
            _grant = grant;
            _chest = null;
        }

        /// <summary>Montre le coffre n° <paramref name="index"/> du profil, fermé, avec son contenu.</summary>
        public void PreviewChest(IGameSession s, int index, string title = null)
        {
            if (index < 0 || index >= s.Profile.Chests.Count) return;
            _chest = s.Profile.Chests[index];
            _chestIndex = index;
            _grant = null;
            Begin(Stage.Preview, title ?? Chests.Name(_chest.Rarity).ToUpperInvariant(), _chest.Source);
            if (title != null) _subtitle = Chests.Name(_chest.Rarity);
        }

        private void Begin(Stage stage, string title, string subtitle)
        {
            _stage = stage;
            _time = 0f;
            _title = title;
            _subtitle = subtitle;
            _burstDone = false;
            _ticks = 0;
            _multiplierSound = false;
            _particles.Clear();
        }

        public void Hide()
        {
            _stage = Stage.Hidden;
            _chest = null;
            _grant = null;
            _particles.Clear();
        }

        /// <summary>Ouvre le coffre de l'aperçu : contenu donné et sauvegardé tout de suite, puis l'animation.</summary>
        private void Open(IGameSession s)
        {
            var profile = s.Profile;
            int index = _chestIndex >= 0 && _chestIndex < profile.Chests.Count && profile.Chests[_chestIndex] == _chest
                ? _chestIndex
                : profile.Chests.IndexOf(_chest);
            var grant = Chests.Open(profile, index);
            if (grant == null)
            {
                Hide();
                return;
            }
            s.SaveProfile();
            _grant = grant;
            _stage = Stage.Opening;
            _time = 0f;
            _title = Chests.Name(_chest.Rarity).ToUpperInvariant();
            _subtitle = null;
        }

        public void Draw(UiCanvas ui, IGameSession s)
        {
            if (_stage == Stage.Hidden) return;
            _time += ui.DeltaTime;
            _particles.Update(ui.DeltaTime);

            float appear = Mathf.Clamp01(_time / 0.25f);
            if (_stage != Stage.Preview) appear = 1f;
            ui.Image(new Rect(0f, 0f, ui.W, ui.H), "bg_rewards", UiCanvas.WithAlpha(Color.white, appear), UiFit.Cover);
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.04f, 0.12f, 0.28f * appear));
            UiKit.EdgeShade(ui, new Rect(0f, 0f, ui.W, 300f), false, new Color(0.02f, 0.05f, 0.13f, 0f));

            var safe = ui.Safe;
            ui.Text(new Rect(0f, safe.y + 40f, ui.W, 110f), _title, 92f, Color.white, UiFont.Black, UiAlign.Center, UiTextFx.Outline);
            if (!string.IsNullOrEmpty(_subtitle))
                ui.Text(new Rect(0f, safe.y + 140f, ui.W, 50f), _subtitle, 36f, UiTheme.Yellow, UiFont.ExtraBold, UiAlign.Center,
                        UiTextFx.Shadow);

            switch (_stage)
            {
                case Stage.Preview: DrawPreview(ui, s); break;
                case Stage.Opening: DrawOpening(ui); break;
                case Stage.Reveal: DrawReveal(ui); break;
            }
            _particles.Draw(ui);
        }

        // ------------------------------------------------------------------ Coffre fermé

        /// <summary>Coffre posé sur le sommet enneigé du fond (centre bas de l'image).</summary>
        private static Vector2 ChestCenter(UiCanvas ui) => new Vector2(ui.W * 0.5f, ui.H * 0.645f);

        private void DrawPreview(UiCanvas ui, IGameSession s)
        {
            var center = ChestCenter(ui);
            float bob = Mathf.Sin(_time * 2.2f) * 8f;
            DrawGlow(ui, center, 520f, UiTheme.RarityColor(_chest.Rarity), 0.55f + 0.15f * Mathf.Sin(_time * 3f));
            ui.Image(UiCanvas.Centered(center + new Vector2(0f, bob), 400f, 400f), "chest_closed", Color.white, UiFit.Contain);

            // Contenu annoncé : exactement ce que le coffre donnera.
            ui.Text(new Rect(0f, ui.Safe.y + 196f, ui.W, 46f), "CONTENU DU COFFRE", 34f, UiTheme.TextDim, UiFont.Black, UiAlign.Center,
                    UiTextFx.Shadow);
            DrawContents(ui, ContentsOf(_chest, s.Profile), ui.Safe.y + 246f, 1f, 0f);

            float by = ui.Safe.yMax - 150f;
            if (UiKit.Button(ui, "reward_later", new Rect(ui.W * 0.5f - 470f, by, 320f, 112f), "PLUS TARD", null, UiButtonStyle.Dark)
                || ui.BackPressed)
            {
                Hide();
                return;
            }
            float pulse = 1f + 0.03f * Mathf.Sin(ui.Time * 4.5f);
            if (UiKit.Button(ui, "reward_open", UiCanvas.Scale(new Rect(ui.W * 0.5f - 120f, by - 14f, 590f, 140f), pulse), "OUVRIR",
                             "unlock", UiButtonStyle.Primary, true, 76f))
                Open(s);
        }

        // ------------------------------------------------------------------ Ouverture

        private void DrawOpening(UiCanvas ui)
        {
            var center = ChestCenter(ui);
            var color = UiTheme.RarityColor(_chest.Rarity);
            // Toucher l'écran : on passe directement à l'ouverture.
            if (_time < ShakeTime && ui.Button("reward_skip", new Rect(0f, 0f, ui.W, ui.H), true, true).Clicked) _time = ShakeTime;
            float k = Mathf.Clamp01(_time / ShakeTime);
            float shake = Mathf.Sin(_time * 55f) * (2f + 9f * k * k);
            float squash = 1f + 0.05f * Mathf.Sin(_time * 38f) * k;
            DrawGlow(ui, center, 520f + 160f * k, color, 0.5f + 0.5f * k);
            ui.PushRotation(shake, center + new Vector2(0f, 180f));
            ui.Image(UiCanvas.Centered(center, 400f * squash, 400f / squash), "chest_closed", Color.white, UiFit.Contain);
            ui.PopRotation();
            if (_time >= ShakeTime)
            {
                _stage = Stage.Reveal;
                _time = 0f;
            }
        }

        // ------------------------------------------------------------------ Révélation

        private void DrawReveal(UiCanvas ui)
        {
            var center = ChestCenter(ui);
            bool chest = _chest != null;
            if (!_burstDone)
            {
                _burstDone = true;
                _ticks = 0;
                _multiplierSound = false;
                UiCanvas.PlaySound(chest ? UiSound.ChestOpen : UiSound.Reward);
                var at = chest ? center + new Vector2(0f, -60f) : new Vector2(ui.W * 0.5f, ui.H * 0.45f);
                _particles.Burst(at, 70, UiParticleShape.Confetti, 1250f, 110f);
                _particles.Burst(at, 18, UiParticleShape.Sparkle, 700f, 360f, null, 110f, 1.1f);
                if (_grant.Coins > 0) _particles.Burst(at, 14, UiParticleShape.Coin, 1100f, 80f, null, 54f, 1.5f);
                if (_grant.Gems > 0) _particles.Burst(at, 8, UiParticleShape.Gem, 1000f, 80f, null, 50f, 1.5f);
                if (_grant.MultiplierUp) _particles.Burst(at, 12, UiParticleShape.Sparkle, 900f, 360f, MultiplierSparks, 80f, 1.2f);
            }

            float flash = 1f - Mathf.Clamp01(_time / 0.35f);
            if (chest)
            {
                DrawGlow(ui, center, 760f, UiTheme.RarityColor(_chest.Rarity), 0.9f);
                float pop = HudScreen.PopScale(_time);
                ui.Image(UiCanvas.Centered(center, 420f * pop, 420f * pop), "chest_open", Color.white, UiFit.Contain);
                DrawContents(ui, ContentsOf(_grant), ui.Safe.y + 220f, Mathf.Clamp01((_time - 0.15f) / 0.3f), _time - 0.15f);
            }
            else
            {
                // Récompense simple : une grande tuile au centre.
                DrawGlow(ui, new Vector2(ui.W * 0.5f, ui.H * 0.47f), 640f, UiTheme.Yellow, 0.8f);
                DrawContents(ui, ContentsOf(_grant), ui.H * 0.47f - 150f, 1f, _time, 1.35f);
            }
            if (flash > 0f) ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(1f, 1f, 1f, 0.75f * flash));

            if (_time > 0.6f)
            {
                var r = new Rect(ui.W * 0.5f - 230f, ui.Safe.yMax - 150f, 460f, 120f);
                if (UiKit.Button(ui, "reward_done", UiCanvas.Scale(r, HudScreen.PopScale(_time - 0.6f)), "SUPER !", null,
                                 UiButtonStyle.Primary, true, 64f) || ui.BackPressed)
                    Hide();
            }
        }

        // ------------------------------------------------------------------ Contenu

        private struct Entry
        {
            public string Image;
            public int Amount;
            public string Label;
            public Color Color;
            public UiFit Fit;
            public string Note;
            /// <summary>Dessin de planche (très allongé) : montré à l'horizontale.</summary>
            public bool Board;
            /// <summary>Multiplicateur de score qui monte (mission) : de <see cref="From"/> à <see cref="To"/>.</summary>
            public bool Multiplier;
            public float From, To;
        }

        private readonly Entry[] _entries = new Entry[3];
        private int _entryCount;

        /// <summary>Contenu annoncé d'un coffre fermé (l'objet qu'on aurait obtenu entre-temps est signalé).</summary>
        private Entry[] ContentsOf(ChestData chest, PlayerProfile profile)
        {
            _entryCount = 0;
            if (chest.Coins > 0) AddEntry("coin", chest.Coins, "pièces", UiTheme.Gold);
            if (chest.Gems > 0) AddEntry("gem", chest.Gems, "gemmes", UiTheme.Gem);
            var item = chest.ItemDef;
            if (item != null)
                AddItem(item, profile.Owns(item) ? "déjà à toi : sa valeur en monnaie" : item.KindName);
            return _entries;
        }

        /// <summary>Ce qui a été reçu.</summary>
        private Entry[] ContentsOf(RewardGrant grant)
        {
            _entryCount = 0;
            if (grant.Coins > 0) AddEntry("coin", grant.Coins, "pièces", UiTheme.Gold);
            if (grant.Gems > 0) AddEntry("gem", grant.Gems, "gemmes", UiTheme.Gem);
            if (grant.Item != null)
                AddItem(grant.Item, grant.ItemConverted ? "déjà à toi : changé en monnaie" : "NOUVEAU !");
            if (grant.MultiplierUp && _entryCount < _entries.Length)
                _entries[_entryCount++] = new Entry
                {
                    Image = "trending", Label = "multiplicateur", Color = UiTheme.Yellow, Multiplier = true,
                    From = grant.MultiplierFrom, To = grant.MultiplierTo,
                };
            return _entries;
        }

        private void AddEntry(string image, int amount, string label, Color color)
        {
            if (_entryCount >= _entries.Length) return;
            _entries[_entryCount++] = new Entry { Image = image, Amount = amount, Label = label, Color = color, Fit = UiFit.Contain };
        }

        private void AddItem(ShopItem item, string note)
        {
            if (_entryCount >= _entries.Length) return;
            _entries[_entryCount++] = new Entry
            {
                Image = item.Image, Amount = 0, Label = item.Name, Color = UiTheme.RarityColor(item.Rarity),
                Fit = item.Kind == ShopItemKind.Rider ? UiFit.Cover : UiFit.Contain, Note = note,
                Board = item.Kind == ShopItemKind.Board,
            };
        }

        /// <summary>
        /// Tuiles du contenu, centrées sur une rangée. <paramref name="age"/> : temps depuis la révélation (les tuiles
        /// sautent l'une après l'autre, les nombres défilent) ; négatif : rien encore.
        /// </summary>
        private void DrawContents(UiCanvas ui, Entry[] entries, float top, float alpha, float age, float scale = 1f)
        {
            if (_entryCount == 0 || alpha <= 0f) return;
            float w = 270f * scale, h = 250f * scale, gap = 30f;
            float x0 = ui.W * 0.5f - (_entryCount * w + (_entryCount - 1) * gap) * 0.5f;
            for (int i = 0; i < _entryCount; i++)
            {
                var e = entries[i];
                float local = age - i * 0.18f;
                if (age > 0f && local < 0f) continue;
                float pop = age > 0f ? HudScreen.PopScale(local) : 1f;
                var r = UiCanvas.Scale(new Rect(x0 + i * (w + gap), top, w, h), pop);
                ui.Fill(r, UiCanvas.WithAlpha(UiTheme.PanelSolid, 0.92f * alpha), 28f);
                ui.Border(r, UiCanvas.WithAlpha(e.Color, 0.8f * alpha), 4f, 28f);
                var imageRect = UiCanvas.Centered(new Vector2(r.center.x, r.y + r.height * 0.36f), r.height * 0.5f, r.height * 0.5f);
                if (e.Board)
                {
                    // Planche couchée en travers de la tuile, légèrement inclinée.
                    ui.PushRotation(-78f, imageRect.center);
                    ui.Image(UiCanvas.Centered(imageRect.center, r.width * 0.23f, r.width * 0.82f), e.Image,
                             UiCanvas.WithAlpha(Color.white, alpha), UiFit.Contain);
                    ui.PopRotation();
                }
                else if (e.Multiplier) UiKit.Icon(ui, UiCanvas.Scale(imageRect, 0.8f), e.Image, UiCanvas.WithAlpha(e.Color, alpha));
                else ui.Image(imageRect, e.Image, UiCanvas.WithAlpha(Color.white, alpha), e.Fit, e.Fit == UiFit.Cover ? 18f : 0f);
                string text;
                if (e.Multiplier)
                {
                    // L'ancien multiplicateur, puis le nouveau.
                    bool after = age <= 0f || local > 0.55f;
                    text = UiFormat.Multiplier(after ? e.To : e.From);
                    if (after && age > 0f && !_multiplierSound)
                    {
                        _multiplierSound = true;
                        UiCanvas.PlaySound(UiSound.Reward, 1.26f); // une tierce plus haut : le multiplicateur monte
                    }
                }
                else if (e.Amount > 0)
                {
                    // Les nombres défilent jusqu'à la valeur reçue.
                    float k = age > 0f ? 1f - Mathf.Pow(1f - Mathf.Clamp01(local / 0.9f), 3f) : 1f;
                    text = UiFormat.Join("+", Mathf.RoundToInt(e.Amount * k));
                    if (i == 0 && age > 0f)
                    {
                        // Petits tics de plus en plus aigus pendant que le premier nombre défile.
                        int due = Mathf.Min(10, (int)(local / 0.08f));
                        if (due > _ticks)
                        {
                            _ticks = due;
                            UiCanvas.PlaySound(UiSound.Tick, 1f + 0.04f * due);
                        }
                    }
                }
                else text = e.Label;
                UiKit.FitText(ui, new Rect(r.x + 12f, r.y + r.height * 0.66f, r.width - 24f, r.height * 0.2f), text, 46f * scale,
                              UiCanvas.WithAlpha(e.Color, alpha), UiFont.Black, UiAlign.Center);
                string sub = e.Amount > 0 || e.Multiplier ? e.Label : e.Note;
                if (!string.IsNullOrEmpty(sub))
                    UiKit.FitText(ui, new Rect(r.x + 12f, r.y + r.height * 0.84f, r.width - 24f, r.height * 0.13f), sub, 26f * scale,
                                  UiCanvas.WithAlpha(e.Note == "NOUVEAU !" ? UiTheme.Yellow : UiTheme.TextDim, alpha), UiFont.Bold,
                                  UiAlign.Center);
            }
        }

        private static readonly Color[] MultiplierSparks = { UiTheme.Yellow, Color.white };

        private static void DrawGlow(UiCanvas ui, Vector2 center, float size, Color color, float alpha)
        {
            ui.Image(UiCanvas.Centered(center, size, size), "glow", UiCanvas.WithAlpha(color, 0.55f * alpha), UiFit.Stretch);
            ui.Image(UiCanvas.Centered(center, size * 0.6f, size * 0.6f), "glow", new Color(1f, 1f, 1f, 0.45f * alpha), UiFit.Stretch);
        }
    }
}
