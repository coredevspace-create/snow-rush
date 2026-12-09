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
        /// <summary>Personnalisation et boutique : rider entre les catégories et le panneau de droite.</summary>
        Customize,
    }

    /// <summary>
    /// Ce que l'interface voit du jeu et ce qu'elle peut lui demander. Les écrans ne dépendent que de ceci
    /// (et du profil), ce qui permet de les prévisualiser hors de Unity avec des données d'exemple.
    /// </summary>
    public interface IGameSession
    {
        SessionPhase Phase { get; }
        /// <summary>Mode joué (Descente ou Sans fin), gardé dans le profil.</summary>
        GameMode Mode { get; }
        /// <summary>Choisit le mode (au menu). Faux si le mode n'est pas disponible dans cette scène.</summary>
        bool SelectMode(GameMode mode);
        /// <summary>Carte jouée (<see cref="MapCatalog"/>), gardée dans le profil.</summary>
        MapId Map { get; }
        /// <summary>Choisit la carte (au menu). Faux si elle n'est pas jouable dans cette scène.</summary>
        bool SelectMap(MapId map);
        /// <summary>Vrai si la carte peut être choisie : disponible, et sa piste présente dans la scène.</summary>
        bool MapPlayable(MapId map);
        /// <summary>Vies restantes (mode Sans fin ; 0 en Descente).</summary>
        int Lives { get; }
        /// <summary>Vies au départ (mode Sans fin ; 0 en Descente).</summary>
        int MaxLives { get; }
        /// <summary>Niveau de difficulté atteint, 1 à 10 (mode Sans fin ; 0 en Descente).</summary>
        int DifficultyLevel { get; }
        /// <summary>Vitesse plafond actuelle (km/h), croissante en mode Sans fin.</summary>
        float SpeedCapKmh { get; }
        bool Paused { get; }
        /// <summary>Temps passé dans la phase (s, temps réel).</summary>
        float PhaseTime { get; }
        float CountdownLeft { get; }
        /// <summary>Durée du compte à rebours en cours (s) : court pour REJOUER.</summary>
        float CountdownDuration { get; }
        float RunTime { get; }
        ScoreTracker Score { get; }
        float SpeedKmh { get; }
        /// <summary>Distance parcourue depuis le départ (m).</summary>
        float Distance { get; }
        /// <summary>Distance de l'arrivée (m) ; 0 en mode Sans fin (pas d'arrivée).</summary>
        float FinishDistance { get; }
        /// <summary>Pièces posées sur la piste ; 0 en mode Sans fin (pas de total).</summary>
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
        /// <summary>Habille le rider de cette tenue (essayage en boutique) ; la tenue équipée : <c>Profile.Look</c>.</summary>
        void PreviewLook(RiderLook look);
        /// <summary>Rotation du rider sur lui-même dans les menus (degrés, aperçu qu'on fait tourner au doigt) ; 0 = de face.</summary>
        float PreviewYaw { set; }
        /// <summary>
        /// Caméra des menus autour du rider : x = élévation (degrés, positif : vue d'au-dessus), y = distance (part de la
        /// distance normale, moins de 1 : plus près). (0, 1) : cadrage normal.
        /// </summary>
        Vector2 PreviewOrbit { set; }
        ShowcaseView Showcase { set; }
        /// <summary>
        /// Fond illustré derrière le rider dans les menus (image de Resources/UI) ; null : le décor 3D (en course,
        /// écran de fin).
        /// </summary>
        string Backdrop { set; }
        /// <summary>Le décor est de nuit (réglage Jour / nuit, heure réelle, carte NUIT).</summary>
        bool IsNight { get; }
        /// <summary>Numéro du jour (date du téléphone, <see cref="SnowRush.Simulation.DailyShop.DayNumber"/>) : cadeaux, missions.</summary>
        int Today { get; }
        /// <summary>Applique les réglages du profil (sensibilité, caméra, qualité, jour/nuit...).</summary>
        void ApplySettings();
        /// <summary>Moment de la journée affiché par le décor (« jour », « crépuscule », « nuit », « aube ») ; null sans cycle.</summary>
        string DayMoment { get; }

        string[] QualityNames { get; }
        /// <summary>Niveau de qualité graphique actif.</summary>
        int QualityLevel { get; }
        float Fps { get; }
        string Version { get; }
    }
}
