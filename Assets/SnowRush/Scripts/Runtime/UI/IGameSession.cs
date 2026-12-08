using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    public enum SessionPhase
    {
        /// <summary>Menus : le rider attend au départ.</summary>
        Menu,
        Countdown,
        Running,
        /// <summary>Ligne d'arrivée franchie : écran de fin.</summary>
        Finished,
    }

    /// <summary>Cadrage de la caméra derrière les menus.</summary>
    public enum ShowcaseView
    {
        /// <summary>Caméra de course (derrière le rider).</summary>
        None,
        /// <summary>Menu principal : rider au centre.</summary>
        Menu,
        /// <summary>Personnalisation : rider entre les catégories et la grille.</summary>
        Customize,
    }

    /// <summary>
    /// Ce que l'interface voit du jeu et ce qu'elle peut lui demander. Les écrans ne dépendent que de ceci
    /// (et du profil), ce qui permet de les prévisualiser hors de Unity avec des données d'exemple.
    /// </summary>
    public interface IGameSession
    {
        SessionPhase Phase { get; }
        bool Paused { get; }
        /// <summary>Temps passé dans la phase (s, temps réel).</summary>
        float PhaseTime { get; }
        float CountdownLeft { get; }
        float RunTime { get; }
        ScoreTracker Score { get; }
        float SpeedKmh { get; }
        /// <summary>Distance parcourue depuis le départ (m).</summary>
        float Distance { get; }
        float FinishDistance { get; }
        int CoinsTotal { get; }
        bool Airborne { get; }
        /// <summary>Incrémenté à chaque figure notée ; <see cref="LastTrick"/> la décrit.</summary>
        int TrickSerial { get; }
        TrickAward LastTrick { get; }
        /// <summary>Incrémenté à chaque chute.</summary>
        int CrashSerial { get; }
        /// <summary>Bilan de la dernière descente terminée et ce qu'elle a rapporté.</summary>
        RunReport LastReport { get; }
        RunRewards LastRewards { get; }
        /// <summary>Pièces gardées de la dernière descente abandonnée (0 si aucune), pour l'annoncer au menu.</summary>
        int AbandonedCoins { get; set; }

        PlayerProfile Profile { get; }
        void SaveProfile();
        void ResetProgress();

        void StartRun();
        void ReturnToMenu();
        void SetPaused(bool paused);

        /// <summary>Doigt qui dirige (pixels d'écran, origine en bas à gauche) : point d'appui et position.</summary>
        bool TryGetSteerFinger(out Vector2 anchor, out Vector2 finger);
        /// <summary>Déplacement du doigt (pixels) qui donne un virage complet.</summary>
        float SteerRangePixels { get; }
        /// <summary>Bouton figure : <paramref name="down"/> à l'appui (saut au sol), <paramref name="grab"/> tant qu'il faut tenir la planche.</summary>
        void TrickButton(bool down, bool grab);

        /// <summary>Montre une planche sur le rider (essayage) ; null = planche équipée.</summary>
        void PreviewBoard(string boardId);
        /// <summary>Montre un rider (tenue et accessoires) à la place du rider équipé (essayage) ; null = rider équipé.</summary>
        void PreviewRider(string riderId);
        ShowcaseView Showcase { set; }
        /// <summary>Applique les réglages du profil (sensibilité, caméra, qualité...).</summary>
        void ApplySettings();

        string[] QualityNames { get; }
        /// <summary>Niveau de qualité graphique actif.</summary>
        int QualityLevel { get; }
        float Fps { get; }
        string Version { get; }
    }
}
