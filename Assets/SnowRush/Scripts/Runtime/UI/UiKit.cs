using System.Text;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>Couleurs de l'interface (bleu nuit, bleu glacier, jaune « JOUER »).</summary>
    public static class UiTheme
    {
        public static readonly Color Panel = new Color(0.035f, 0.07f, 0.155f, 0.88f);
        public static readonly Color PanelSolid = new Color(0.05f, 0.095f, 0.2f, 0.97f);
        public static readonly Color PanelLight = new Color(0.1f, 0.18f, 0.35f, 0.92f);
        public static readonly Color Stroke = new Color(0.45f, 0.65f, 1f, 0.22f);
        public static readonly Color Blue = new Color(0.16f, 0.52f, 1f);
        public static readonly Color BlueDark = new Color(0.06f, 0.27f, 0.68f);
        public static readonly Color Sky = new Color(0.47f, 0.78f, 1f);
        public static readonly Color Yellow = new Color(1f, 0.79f, 0.15f);
        public static readonly Color YellowDark = new Color(0.78f, 0.47f, 0.02f);
        public static readonly Color Ink = new Color(0.06f, 0.1f, 0.2f);
        public static readonly Color TextDim = new Color(0.7f, 0.79f, 0.92f);
        public static readonly Color Green = new Color(0.33f, 0.87f, 0.47f);
        public static readonly Color Red = new Color(1f, 0.37f, 0.33f);
        public static readonly Color Orange = new Color(1f, 0.6f, 0.2f);
        public static readonly Color Gem = new Color(0.75f, 0.52f, 1f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.3f);
        public static readonly Color Dim = new Color(0.01f, 0.03f, 0.08f, 0.62f);

        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Commune => new Color(0.75f, 0.81f, 0.88f),
            Rarity.Rare => new Color(0.36f, 0.66f, 1f),
            Rarity.Epique => new Color(0.74f, 0.47f, 1f),
            _ => new Color(1f, 0.66f, 0.16f),
        };
    }

    public enum UiButtonStyle
    {
        /// <summary>Jaune : action principale (JOUER, REJOUER).</summary>
        Primary,
        /// <summary>Bleu : action secondaire.</summary>
        Secondary,
        /// <summary>Bleu nuit : retour, menu.</summary>
        Dark,
        /// <summary>Rouge : action destructrice.</summary>
        Danger,
    }

    /// <summary>Éléments d'interface réutilisables : panneaux, boutons, pastilles de monnaie, barres, en-têtes.</summary>
    public static class UiKit
    {
        public const float Margin = 40f;

        public static void Icon(UiCanvas ui, Rect r, string name, Color color)
            => ui.Image(r, "Icons/ico_" + name, color, UiFit.Contain);

        /// <summary>Icône blanche teintée, ou image en couleur pour « coin » et « gem ».</summary>
        public static void IconOrImage(UiCanvas ui, Rect r, string name, Color color)
        {
            if (name == "coin" || name == "gem") ui.Image(Inflate(r, r.width * 0.12f), name, Color.white, UiFit.Contain);
            else Icon(ui, r, name, color);
        }

        private static Rect Inflate(Rect r, float d) => UiCanvas.Inflate(r, d);

        /// <summary>Panneau translucide bleu nuit avec léger contour et ombre portée.</summary>
        public static void Panel(UiCanvas ui, Rect r, float radius = 30f, Color? color = null)
        {
            ui.Fill(new Rect(r.x, r.y + 8f, r.width, r.height), new Color(0f, 0.01f, 0.05f, 0.28f), radius);
            ui.Fill(r, color ?? UiTheme.Panel, radius);
            ui.Border(r, UiTheme.Stroke, 2f, radius);
        }

        /// <summary>Bouton « 3D » avec relief : s'enfonce sous le doigt.</summary>
        public static bool Button(UiCanvas ui, string id, Rect r, string label, string icon = null,
                                  UiButtonStyle style = UiButtonStyle.Secondary, bool interactable = true, float textSize = 0f)
        {
            var state = ui.Button(id, r, interactable);
            DrawButton(ui, r, label, icon, style, state.Pressed, interactable, textSize);
            return state.Clicked;
        }

        public static void DrawButton(UiCanvas ui, Rect r, string label, string icon, UiButtonStyle style, bool pressed,
                                      bool interactable = true, float textSize = 0f)
        {
            Color body, lip, text;
            switch (style)
            {
                case UiButtonStyle.Primary: body = UiTheme.Yellow; lip = UiTheme.YellowDark; text = UiTheme.Ink; break;
                case UiButtonStyle.Dark: body = UiTheme.PanelLight; lip = new Color(0.02f, 0.05f, 0.12f, 0.95f); text = Color.white; break;
                case UiButtonStyle.Danger: body = UiTheme.Red; lip = new Color(0.55f, 0.1f, 0.1f); text = Color.white; break;
                default: body = UiTheme.Blue; lip = UiTheme.BlueDark; text = Color.white; break;
            }
            if (!interactable)
            {
                body = new Color(0.22f, 0.27f, 0.36f, 0.9f);
                lip = new Color(0.1f, 0.13f, 0.2f, 0.9f);
                text = new Color(0.68f, 0.73f, 0.8f);
            }

            float radius = Mathf.Min(24f, r.height * 0.32f);
            const float depth = 8f;
            float press = pressed ? depth * 0.7f : 0f;
            ui.Fill(new Rect(r.x, r.y + depth, r.width, r.height), new Color(0f, 0.01f, 0.05f, 0.25f), radius);
            ui.Fill(new Rect(r.x, r.y + depth * 0.6f, r.width, r.height), lip, radius);
            var face = new Rect(r.x, r.y + press, r.width, r.height - depth * 0.15f);
            ui.Fill(face, body, radius);
            float shine = style == UiButtonStyle.Dark || !interactable ? 0.06f : 0.13f;
            ui.Fill(new Rect(face.x + 6f, face.y + 5f, face.width - 12f, face.height * 0.42f), new Color(1f, 1f, 1f, shine), radius * 0.8f);
            if (pressed) ui.Fill(face, new Color(0f, 0f, 0f, 0.12f), radius);

            float size = textSize > 0f ? textSize : Mathf.Clamp(r.height * 0.44f, 24f, 72f);
            float iconSize = string.IsNullOrEmpty(icon) ? 0f : size * 0.95f;
            float gap = iconSize > 0f && !string.IsNullOrEmpty(label) ? size * 0.2f : 0f;
            float labelWidth = string.IsNullOrEmpty(label) ? 0f : ui.TextWidth(label, size, UiFont.Black);
            float room = face.width - 36f;
            if (iconSize + gap + labelWidth > room && labelWidth > 0f)
            {
                // Libellé trop long pour le bouton : on réduit le texte.
                float k = Mathf.Max(0.5f, (room - iconSize - gap) / labelWidth);
                size *= k;
                labelWidth *= k;
            }
            float total = iconSize + gap + labelWidth;
            float x = face.center.x - total * 0.5f;
            if (iconSize > 0f) Icon(ui, new Rect(x, face.center.y - iconSize * 0.5f, iconSize, iconSize), icon, text);
            if (labelWidth > 0f)
                ui.Text(new Rect(x + iconSize + gap, face.y, labelWidth + 8f, face.height), label, size, text, UiFont.Black);
        }

        /// <summary>Bouton carré à icône (pause, réglages, retour).</summary>
        public static bool IconButton(UiCanvas ui, string id, Rect r, string icon, Color? body = null)
        {
            var state = ui.Button(id, r);
            float radius = r.height * 0.26f;
            var face = pressedOffset(r, state.Pressed);
            ui.Fill(new Rect(r.x, r.y + 6f, r.width, r.height), new Color(0f, 0.01f, 0.05f, 0.3f), radius);
            ui.Fill(face, body ?? UiTheme.Panel, radius);
            ui.Border(face, UiTheme.Stroke, 2f, radius);
            float s = r.height * 0.58f;
            Icon(ui, UiCanvas.Centered(face.center, s, s), icon, Color.white);
            return state.Clicked;
        }

        private static Rect pressedOffset(Rect r, bool pressed) => pressed ? new Rect(r.x, r.y + 4f, r.width, r.height) : r;

        /// <summary>Pastille de monnaie (pièces, gemmes) avec bouton « + ». Renvoie vrai si « + » est touché.</summary>
        public static bool CurrencyPill(UiCanvas ui, string id, Rect r, string texture, int amount)
        {
            var state = ui.Button(id, r);
            float h = r.height;
            ui.Fill(r, new Color(0.02f, 0.05f, 0.12f, 0.78f), h * 0.5f);
            ui.Border(r, UiTheme.Stroke, 2f, h * 0.5f);
            ui.Image(new Rect(r.x - h * 0.12f, r.y - h * 0.12f, h * 1.24f, h * 1.24f), texture, Color.white, UiFit.Contain);
            ui.Text(new Rect(r.x + h * 1.2f, r.y, r.width - h * 2.2f, h), UiFormat.Number(amount), h * 0.52f, Color.white,
                    UiFont.ExtraBold);
            var plus = new Rect(r.xMax - h * 0.86f, r.y + h * 0.14f, h * 0.72f, h * 0.72f);
            ui.Fill(plus, state.Pressed ? UiTheme.BlueDark : UiTheme.Blue, h * 0.2f);
            Icon(ui, UiCanvas.Inset(plus, h * 0.1f), "add", Color.white);
            return state.Clicked;
        }

        public enum TopBarAction
        {
            None,
            BuyCoins,
            BuyGems,
            Premium,
            Settings,
        }

        /// <summary>Barre de monnaies en haut à droite : pièces, gemmes, Premium et réglages (facultatif).</summary>
        public static TopBarAction TopBar(UiCanvas ui, PlayerProfile profile, bool settingsButton = true)
        {
            var action = TopBarAction.None;
            var safe = ui.Safe;
            float h = 64f, y = safe.y + 28f;
            float x = safe.xMax - Margin;
            if (settingsButton)
            {
                x -= h + 8f;
                if (IconButton(ui, "top_settings", new Rect(x, y - 4f, h + 8f, h + 8f), "settings")) action = TopBarAction.Settings;
                x -= 22f;
            }

            float premiumW = 230f;
            x -= premiumW;
            var premium = new Rect(x, y, premiumW, h);
            var p = ui.Button("top_premium", premium);
            ui.Fill(premium, p.Pressed ? UiTheme.YellowDark : new Color(0.98f, 0.66f, 0.1f), h * 0.5f);
            ui.Fill(new Rect(premium.x + 4f, premium.y + 4f, premium.width - 8f, h * 0.42f), new Color(1f, 1f, 1f, 0.18f), h * 0.4f);
            ui.Image(new Rect(premium.x + 14f, premium.y + 9f, h - 18f, h - 18f), "crown", Color.white, UiFit.Contain);
            ui.Text(new Rect(premium.x + h - 2f, premium.y, premiumW - h, h), "PREMIUM", 32f, UiTheme.Ink, UiFont.Black);
            if (p.Clicked) action = TopBarAction.Premium;
            x -= 22f;

            float gemW = 210f;
            x -= gemW;
            if (CurrencyPill(ui, "top_gems", new Rect(x, y, gemW, h), "gem", profile.Gems)) action = TopBarAction.BuyGems;
            x -= 26f;
            float coinW = 250f;
            x -= coinW;
            if (CurrencyPill(ui, "top_coins", new Rect(x, y, coinW, h), "coin", profile.Coins)) action = TopBarAction.BuyCoins;
            return action;
        }

        /// <summary>En-tête d'écran secondaire : bouton retour et titre. Renvoie vrai si retour.</summary>
        public static bool Header(UiCanvas ui, string title, string subtitle = null)
        {
            var safe = ui.Safe;
            var back = new Rect(safe.x + Margin, safe.y + 24f, 88f, 88f);
            bool clicked = IconButton(ui, "header_back", back, "chevron_left");
            ui.Text(new Rect(back.xMax + 26f, back.y - 4f, 1000f, 96f), title, 76f, Color.white, UiFont.Black, UiAlign.Left, UiTextFx.Shadow);
            if (!string.IsNullOrEmpty(subtitle))
            {
                float w = ui.TextWidth(title, 76f, UiFont.Black);
                ui.Text(new Rect(back.xMax + 26f + w + 24f, back.y + 14f, 600f, 70f), subtitle, 40f, UiTheme.Sky, UiFont.ExtraBold);
            }
            return clicked || ui.BackPressed;
        }

        /// <summary>Barre de progression arrondie.</summary>
        public static void Bar(UiCanvas ui, Rect r, float t, Color fill, Color? back = null)
        {
            float radius = r.height * 0.5f;
            ui.Fill(r, back ?? new Color(0.01f, 0.03f, 0.09f, 0.7f), radius);
            t = Mathf.Clamp01(t);
            if (t <= 0f) return;
            float w = Mathf.Max(r.height, r.width * t);
            var f = new Rect(r.x, r.y, w, r.height);
            ui.Fill(f, fill, radius);
            ui.Fill(new Rect(f.x + 3f, f.y + 2f, f.width - 6f, f.height * 0.4f), new Color(1f, 1f, 1f, 0.22f), radius);
        }

        /// <summary>Petite étiquette arrondie (RECOMMANDÉ, BIENTÔT, RARE...).</summary>
        public static float Tag(UiCanvas ui, Vector2 topLeft, string text, Color back, Color textColor, float size = 26f)
        {
            float w = ui.TextWidth(text, size, UiFont.Black) + size * 1.1f;
            var r = new Rect(topLeft.x, topLeft.y, w, size * 1.5f);
            ui.Fill(r, back, r.height * 0.35f);
            ui.Text(r, text, size, textColor, UiFont.Black, UiAlign.Center);
            return w;
        }

        /// <summary>Badge de niveau : losange bleu avec le numéro.</summary>
        public static void LevelBadge(UiCanvas ui, Vector2 center, float size, int level)
        {
            ui.PushRotation(45f, center);
            ui.Fill(UiCanvas.Centered(center, size * 0.74f, size * 0.74f), UiTheme.BlueDark, size * 0.14f);
            ui.Fill(UiCanvas.Centered(center, size * 0.64f, size * 0.64f), UiTheme.Blue, size * 0.12f);
            ui.PopRotation();
            ui.Text(UiCanvas.Centered(center, size, size), level.ToString(), size * 0.44f, Color.white, UiFont.Black, UiAlign.Center,
                    UiTextFx.Shadow);
        }

        /// <summary>Carte de profil : avatar, nom, niveau, barre d'expérience.</summary>
        public static void ProfileCard(UiCanvas ui, Rect r, PlayerProfile profile)
        {
            Panel(ui, r, 26f);
            float h = r.height;
            var avatar = new Rect(r.x + 14f, r.y + 14f, h - 28f, h - 28f);
            ui.Fill(avatar, UiTheme.BlueDark, avatar.height * 0.5f);
            ui.Image(UiCanvas.Inset(avatar, 3f), "avatar", Color.white, UiFit.Cover, avatar.height * 0.5f);
            int level = Levels.LevelFromXp(profile.Xp, out int into, out int needed);
            float x = avatar.xMax + 20f;
            ui.Text(new Rect(x, r.y + 12f, r.xMax - x - 20f, 44f), profile.Name, 38f, Color.white, UiFont.Black);
            ui.Text(new Rect(x, r.y + 12f, r.xMax - x - 22f, 44f), "NIV. " + level, 32f, UiTheme.Yellow, UiFont.Black, UiAlign.Right);
            Bar(ui, new Rect(x, r.y + h * 0.56f, r.xMax - x - 22f, 18f), into / (float)needed, UiTheme.Sky);
            ui.Text(new Rect(x, r.y + h * 0.56f + 18f, r.xMax - x - 22f, 34f), $"{UiFormat.Number(into)} / {UiFormat.Number(needed)} EXP",
                    24f, UiTheme.TextDim, UiFont.Bold, UiAlign.Right);
        }

        /// <summary>Bannière « coup de pinceau » (combo, figure, chute), légèrement inclinée.</summary>
        public static void Banner(UiCanvas ui, Rect r, string brush, string title, string value, Color valueColor, float tilt,
                                  float alpha = 1f)
        {
            if (alpha <= 0.01f) return;
            ui.PushRotation(tilt, r.center);
            ui.Image(UiCanvas.Inflate(r, 10f), brush, new Color(1f, 1f, 1f, alpha));
            float titleSize = r.height * 0.42f;
            bool hasValue = !string.IsNullOrEmpty(value);
            var titleRect = hasValue ? new Rect(r.x, r.y + r.height * 0.06f, r.width, r.height * 0.5f) : r;
            ui.Text(titleRect, title, titleSize, UiCanvas.WithAlpha(Color.white, alpha), UiFont.Black, UiAlign.Center, UiTextFx.Shadow);
            if (hasValue)
                ui.Text(new Rect(r.x, r.y + r.height * 0.5f, r.width, r.height * 0.44f), value, r.height * 0.34f,
                        UiCanvas.WithAlpha(valueColor, alpha), UiFont.Black, UiAlign.Center, UiTextFx.Shadow);
            ui.PopRotation();
        }

        /// <summary>Ligne de statistique : icône ronde, libellé, valeur à droite.</summary>
        public static void StatRow(UiCanvas ui, Rect r, string icon, string label, string value, Color iconColor, string note = null)
        {
            ui.Fill(r, new Color(1f, 1f, 1f, 0.05f), r.height * 0.3f);
            var circle = new Rect(r.x + 10f, r.y + 8f, r.height - 16f, r.height - 16f);
            ui.Fill(circle, UiCanvas.WithAlpha(iconColor, 0.22f), circle.height * 0.5f);
            IconOrImage(ui, UiCanvas.Inset(circle, circle.height * 0.2f), icon, iconColor);
            ui.Text(new Rect(circle.xMax + 18f, r.y, r.width * 0.6f, r.height), label, r.height * 0.4f, UiTheme.TextDim, UiFont.Bold);
            float valueSize = r.height * 0.46f;
            ui.Text(new Rect(r.x, r.y, r.width - 20f, r.height), value, valueSize, Color.white, UiFont.Black, UiAlign.Right);
            if (!string.IsNullOrEmpty(note))
            {
                float vw = ui.TextWidth(value, valueSize, UiFont.Black);
                float nw = ui.TextWidth(note, r.height * 0.32f, UiFont.Black) + 24f;
                var tag = new Rect(r.xMax - 20f - vw - 16f - nw, r.y + r.height * 0.22f, nw, r.height * 0.56f);
                ui.Fill(tag, UiTheme.Yellow, tag.height * 0.3f);
                ui.Text(tag, note, r.height * 0.32f, UiTheme.Ink, UiFont.Black, UiAlign.Center);
            }
        }

        /// <summary>Dégradé sombre sur un bord de l'écran, pour lire les textes posés sur la scène 3D.</summary>
        public static void EdgeShade(UiCanvas ui, Rect r, bool horizontal, Color color)
            => ui.Image(r, horizontal ? "grad_h" : "grad_v", color);

        /// <summary>Découpe un texte en lignes qui tiennent dans <paramref name="width"/>.</summary>
        public static string[] Wrap(UiCanvas ui, string text, float size, UiFont font, float width)
        {
            var lines = new System.Collections.Generic.List<string>();
            foreach (var paragraph in text.Split('\n'))
            {
                var line = new StringBuilder();
                foreach (var word in paragraph.Split(' '))
                {
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && ui.TextWidth(candidate, size, font) > width)
                    {
                        lines.Add(line.ToString());
                        line.Clear();
                        line.Append(word);
                    }
                    else
                    {
                        line.Clear();
                        line.Append(candidate);
                    }
                }
                lines.Add(line.ToString());
            }
            return lines.ToArray();
        }

        /// <summary>Texte sur plusieurs lignes ; renvoie la hauteur utilisée.</summary>
        public static float Paragraph(UiCanvas ui, Rect r, string text, float size, Color color, UiFont font = UiFont.SemiBold,
                                      UiAlign align = UiAlign.Left)
        {
            var lines = Wrap(ui, text, size, font, r.width);
            float lineHeight = size * 1.22f;
            for (int i = 0; i < lines.Length; i++)
                ui.Text(new Rect(r.x, r.y + i * lineHeight, r.width, lineHeight), lines[i], size, color, font, align);
            return lines.Length * lineHeight;
        }
    }

    /// <summary>Formats d'affichage à la française : « 12 450 », « 1,2 km », « 1:42,3 ».</summary>
    public static class UiFormat
    {
        public static string Number(int value)
        {
            bool negative = value < 0;
            string digits = System.Math.Abs((long)value).ToString();
            var sb = new StringBuilder();
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append(' ');
                sb.Append(digits[i]);
            }
            return negative ? "-" + sb : sb.ToString();
        }

        public static string Distance(float meters)
        {
            if (meters < 1000f) return Mathf.Max(0, Mathf.RoundToInt(meters)) + " m";
            return (meters / 1000f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + " km";
        }

        public static string Time(float seconds)
        {
            if (seconds <= 0f) return "--";
            int tenths = Mathf.RoundToInt(seconds * 10f);
            int minutes = tenths / 600;
            int rest = tenths % 600;
            return $"{minutes}:{rest / 10:00},{rest % 10}";
        }

        public static string Flips(int flips) => flips switch
        {
            0 => "--",
            1 => "Simple",
            2 => "Double",
            3 => "Triple",
            _ => flips + " flips",
        };
    }
}
