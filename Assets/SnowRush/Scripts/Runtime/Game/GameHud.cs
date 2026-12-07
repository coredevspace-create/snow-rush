using System.Collections.Generic;
using System.Text;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Game
{
    /// <summary>
    /// Interface PROVISOIRE de la descente, dessinée en IMGUI (aucun asset nécessaire) : écran titre, compte à
    /// rebours, score, combo, pièces, temps, progression, annonces de figures et de chutes, écran d'arrivée.
    /// L'interface définitive (Phase 7) la remplacera ; la logique de jeu (<see cref="DescentGame"/>) ne changera pas.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private DescentGame game;

        private const float VirtualHeight = 720f;
        private const float PopupLife = 1.9f;

        private struct Popup
        {
            public string Title, Detail;
            public Color Color;
            public float Born;
        }

        private static readonly Color Gold = new Color(1f, 0.8f, 0.25f);
        private static readonly Color Green = new Color(0.45f, 1f, 0.55f);
        private static readonly Color Orange = new Color(1f, 0.62f, 0.25f);
        private static readonly Color Red = new Color(1f, 0.35f, 0.3f);

        private readonly List<Popup> _popups = new List<Popup>();
        private GUIStyle _style;
        private int _shownCombo = 1;
        private float _comboFlash;

        private void OnEnable()
        {
            if (game == null) return;
            game.TrickLanded += OnTrick;
            game.Crashed += OnCrash;
        }

        private void OnDisable()
        {
            if (game == null) return;
            game.TrickLanded -= OnTrick;
            game.Crashed -= OnCrash;
        }

        private void OnTrick(TrickAward award)
        {
            string quality;
            Color color;
            switch (award.Quality)
            {
                case LandingQuality.Perfect: quality = "PARFAIT !"; color = Green; break;
                case LandingQuality.Sloppy: quality = "Réception approximative : combo perdu"; color = Orange; break;
                default: quality = "Bien"; color = Color.white; break;
            }
            string combo = award.Combo > 1 ? $"  x{award.Combo}" : "";
            Push(award.Name.ToUpperInvariant(), $"+{Points(award.Points)}{combo}   {quality}", color);
        }

        private void OnCrash() => Push("CHUTE !", "Combo perdu", Red);

        private void Push(string title, string detail, Color color)
        {
            _popups.Add(new Popup { Title = title, Detail = detail, Color = color, Born = Time.time });
            if (_popups.Count > 3) _popups.RemoveAt(0);
        }

        private void Update()
        {
            _popups.RemoveAll(p => Time.time - p.Born > PopupLife);
            if (game == null) return;
            int combo = game.Score.Combo;
            if (combo > _shownCombo) _comboFlash = 1f;
            _shownCombo = combo;
            _comboFlash = Mathf.MoveTowards(_comboFlash, 0f, Time.deltaTime * 2.5f);
        }

        // ------------------------------------------------------------------ Dessin

        private void OnGUI()
        {
            if (game == null || !game.isActiveAndEnabled) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow };
                _style.normal.textColor = Color.white;
            }

            float scale = Screen.height / VirtualHeight;
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;

            switch (game.Phase)
            {
                case GamePhase.Title: DrawTitle(w); break;
                case GamePhase.Countdown: DrawCountdown(w); break;
                case GamePhase.Running: DrawRun(w); break;
                case GamePhase.Finished: DrawResults(w); break;
            }
            GUI.matrix = previous;
        }

        private void DrawTitle(float w)
        {
            Panel(new Rect(0f, 0f, w, VirtualHeight), new Color(0.02f, 0.05f, 0.12f, 0.35f));
            Text(new Rect(0f, 120f, w, 110f), "SNOW RUSH", 96, Color.white, TextAnchor.MiddleCenter);
            Text(new Rect(0f, 228f, w, 40f), "D E S C E N T E", 28, Gold, TextAnchor.MiddleCenter);

            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 4f);
            Text(new Rect(0f, 380f, w, 50f), "Touchez l'écran pour commencer", 32, new Color(1f, 1f, 1f, pulse), TextAnchor.MiddleCenter);
            if (game.BestScore > 0)
                Text(new Rect(0f, 432f, w, 34f), $"Record : {Points(game.BestScore)} pts   •   meilleur temps {Clock(game.BestTime)}",
                     22, Gold, TextAnchor.MiddleCenter, FontStyle.Normal);

            DrawHelp(w);
            Text(new Rect(0f, VirtualHeight - 30f, w - 16f, 24f), "Version de test : graphismes et interface provisoires",
                 14, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleRight, FontStyle.Normal);
        }

        private void DrawHelp(float w)
        {
            float pw = Mathf.Min(w - 40f, 900f);
            var r = new Rect((w - pw) * 0.5f, VirtualHeight - 150f, pw, 104f);
            Panel(r, new Color(0f, 0f, 0f, 0.45f));
            Text(new Rect(r.x, r.y + 8f, r.width, 28f), "Glisser à gauche / à droite : tourner     •     Glisser vite vers le haut : sauter",
                 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Normal);
            Text(new Rect(r.x, r.y + 38f, r.width, 28f), "En l'air : glisser = rotations (spin, flip)     •     poser un 2e doigt = grab",
                 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Normal);
            Text(new Rect(r.x, r.y + 68f, r.width, 28f), "Clavier : flèches ou Q / D, Espace pour sauter",
                 18, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        private void DrawCountdown(float w)
        {
            DrawHelp(w);
            int n = Mathf.CeilToInt(game.CountdownLeft);
            float frac = game.CountdownLeft - Mathf.Floor(game.CountdownLeft);
            int size = Mathf.RoundToInt(130f + 60f * frac);
            Text(new Rect(0f, 180f, w, 220f), Mathf.Max(1, n).ToString(), size, new Color(1f, 1f, 1f, 0.4f + 0.6f * frac), TextAnchor.MiddleCenter);
        }

        private void DrawRun(float w)
        {
            var score = game.Score;

            // Score et combo (en haut à gauche).
            Text(new Rect(24f, 12f, 420f, 56f), Points(score.Score), 46, Color.white, TextAnchor.UpperLeft);
            if (score.Combo > 1)
            {
                int size = Mathf.RoundToInt(32f + 14f * _comboFlash);
                Text(new Rect(24f, 66f, 200f, 46f), $"x{score.Combo}", size, Gold, TextAnchor.UpperLeft);
                float left = Mathf.Clamp01(score.ComboTimeLeft / Mathf.Max(0.1f, score.ComboWindow));
                Panel(new Rect(28f, 112f, 140f, 6f), new Color(0f, 0f, 0f, 0.4f));
                Panel(new Rect(28f, 112f, 140f * left, 6f), Gold);
            }

            // Pièces et temps (en haut à droite).
            Text(new Rect(w - 324f, 14f, 300f, 40f), $"{score.Coins} / {game.CoinsTotal} pièces", 30, Gold, TextAnchor.UpperRight);
            Text(new Rect(w - 324f, 52f, 300f, 36f), Clock(game.RunTime), 28, Color.white, TextAnchor.UpperRight);

            // Progression vers l'arrivée (en haut au centre).
            float bw = Mathf.Min(360f, w * 0.3f);
            var bar = new Rect((w - bw) * 0.5f, 22f, bw, 8f);
            Panel(bar, new Color(0f, 0f, 0f, 0.4f));
            Panel(new Rect(bar.x, bar.y, bar.width * game.Progress, bar.height), Color.white);
            Text(new Rect(bar.xMax + 8f, 10f, 120f, 30f), "Arrivée", 16, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft, FontStyle.Normal);

            // Vitesse (en bas à gauche).
            Text(new Rect(24f, VirtualHeight - 64f, 300f, 44f), $"{game.SpeedKmh:0} km/h", 30, Color.white, TextAnchor.LowerLeft);

            // Annonces (figures, chutes).
            float y = 150f;
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var p = _popups[i];
                float age = Time.time - p.Born;
                float alpha = Mathf.Clamp01((PopupLife - age) / 0.5f) * Mathf.Clamp01(age / 0.08f);
                float rise = 18f * Mathf.Clamp01(age / PopupLife);
                var c = new Color(p.Color.r, p.Color.g, p.Color.b, alpha);
                Text(new Rect(0f, y - rise, w, 52f), p.Title, 42, c, TextAnchor.MiddleCenter);
                Text(new Rect(0f, y + 44f - rise, w, 32f), p.Detail, 24, new Color(1f, 1f, 1f, alpha), TextAnchor.MiddleCenter, FontStyle.Normal);
                y += 92f;
            }

            if (game.PhaseTime < 0.9f)
            {
                float a = 1f - game.PhaseTime / 0.9f;
                Text(new Rect(0f, 200f, w, 200f), "GO !", Mathf.RoundToInt(150f + 40f * (1f - a)), new Color(Gold.r, Gold.g, Gold.b, a), TextAnchor.MiddleCenter);
            }
        }

        private void DrawResults(float w)
        {
            var score = game.Score;
            float pw = Mathf.Min(w - 40f, 620f), ph = 500f;
            var r = new Rect((w - pw) * 0.5f, (VirtualHeight - ph) * 0.5f, pw, ph);
            Panel(r, new Color(0.02f, 0.05f, 0.12f, 0.72f));

            Text(new Rect(r.x, r.y + 14f, r.width, 64f), "ARRIVÉE !", 54, Gold, TextAnchor.MiddleCenter);
            Text(new Rect(r.x, r.y + 76f, r.width, 72f), $"{Points(score.Score)} pts", 60, Color.white, TextAnchor.MiddleCenter);
            if (game.NewRecord)
            {
                float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 5f);
                Text(new Rect(r.x, r.y + 146f, r.width, 36f), "NOUVEAU RECORD !", 28, new Color(Green.r, Green.g, Green.b, pulse), TextAnchor.MiddleCenter);
            }
            else
            {
                Text(new Rect(r.x, r.y + 146f, r.width, 36f), $"Record : {Points(game.BestScore)} pts", 22, Gold, TextAnchor.MiddleCenter, FontStyle.Normal);
            }

            float y = r.y + 196f;
            string best = score.BestTrickPoints > 0 ? $" (meilleure : {score.BestTrickName}, +{Points(score.BestTrickPoints)})" : "";
            Row(r, ref y, "Temps", Clock(game.RunTime) + (game.NewBestTime ? "  meilleur temps !" : ""));
            Row(r, ref y, "Bonus de temps", $"+{Points(game.TimeBonus)}");
            Row(r, ref y, "Figures", score.TrickCount + best);
            Row(r, ref y, "Pièces", $"{score.Coins} / {game.CoinsTotal}");
            Row(r, ref y, "Chutes", score.CrashCount.ToString());

            if (game.CanRestart)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 4f);
                Text(new Rect(r.x, r.yMax - 58f, r.width, 40f), "Touchez l'écran pour rejouer", 28, new Color(1f, 1f, 1f, pulse), TextAnchor.MiddleCenter);
            }
        }

        private void Row(Rect panel, ref float y, string label, string value)
        {
            Text(new Rect(panel.x + 36f, y, 200f, 32f), label, 22, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleLeft, FontStyle.Normal);
            Text(new Rect(panel.x + 230f, y, panel.width - 266f, 32f), value, 22, Color.white, TextAnchor.MiddleLeft);
            y += 38f;
        }

        // ------------------------------------------------------------------ Outils

        private void Text(Rect r, string text, int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.Bold)
        {
            _style.fontSize = size;
            _style.alignment = anchor;
            _style.fontStyle = style;
            var previous = GUI.color;
            float shadow = Mathf.Max(1f, size / 22f);
            GUI.color = new Color(0f, 0f, 0f, color.a * 0.6f);
            GUI.Label(new Rect(r.x + shadow, r.y + shadow, r.width, r.height), text, _style);
            GUI.color = color;
            GUI.Label(r, text, _style);
            GUI.color = previous;
        }

        private static void Panel(Rect r, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        /// <summary>12345 → « 12 345 » (espaces simples : la police par défaut n'a pas toujours l'espace fine).</summary>
        private static string Points(int value)
        {
            string digits = Mathf.Abs(value).ToString();
            var sb = new StringBuilder();
            if (value < 0) sb.Append('-');
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append(' ');
                sb.Append(digits[i]);
            }
            return sb.ToString();
        }

        /// <summary>Temps « m:ss.cc ».</summary>
        private static string Clock(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            int minutes = (int)(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return $"{minutes}:{rest:00.00}".Replace(',', '.');
        }
    }
}
