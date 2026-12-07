using UnityEngine;

namespace SnowRush.Data
{
    /// <summary>
    /// Réglages des contrôles tactiles. Ces valeurs sont les défauts ; la sensibilité et l'inversion
    /// sont ensuite modifiables par le joueur (menu Paramètres, Phase 3) et sauvegardées.
    /// Les distances sont exprimées en fraction de la largeur/hauteur d'écran pour être identiques
    /// quel que soit le téléphone.
    /// </summary>
    [CreateAssetMenu(menuName = "Snow Rush/Control Settings", fileName = "ControlSettings")]
    public sealed class ControlSettings : ScriptableObject
    {
        [Header("Direction (glisser horizontalement)")]
        [Tooltip("Déplacement horizontal (fraction de largeur d'écran) pour atteindre la direction maximale.")]
        [Range(0.05f, 0.4f)] public float steerRange = 0.16f;
        [Tooltip("Multiplicateur de sensibilité choisi par le joueur.")]
        [Range(0.5f, 2f)] public float steerSensitivity = 1f;
        [Tooltip("Zone morte (fraction de steerRange).")]
        [Range(0f, 0.3f)] public float steerDeadZone = 0.06f;
        [Tooltip("Courbe de réponse : >1 = plus de précision au centre.")]
        [Range(1f, 2.5f)] public float steerExponent = 1.3f;
        [Tooltip("Rapidité de retour au neutre quand le doigt est levé (1/s).")]
        public float steerReleaseRate = 10f;

        [Header("Saut (swipe vers le haut)")]
        [Tooltip("Vitesse verticale minimale du doigt (hauteurs d'écran par seconde).")]
        public float swipeMinSpeed = 1.4f;
        [Tooltip("Déplacement vertical minimal (fraction de hauteur d'écran).")]
        public float swipeMinDistance = 0.05f;
        [Tooltip("Le geste doit être plus vertical qu'horizontal de ce facteur.")]
        public float swipeVerticality = 1.2f;
        [Tooltip("Fenêtre d'analyse du geste (s).")]
        public float swipeWindow = 0.15f;

        [Header("Freinage (glisser vers le bas, au sol)")]
        [Tooltip("Vitesse verticale minimale du doigt vers le bas pour enclencher le freinage (hauteurs d'écran par seconde).")]
        public float brakeSwipeMinSpeed = 0.9f;
        [Tooltip("Déplacement minimal vers le bas pour enclencher le freinage (fraction de hauteur d'écran).")]
        public float brakeSwipeMinDistance = 0.04f;
        [Tooltip("Distance sous le point de départ du geste pour un freinage maximal (fraction de hauteur d'écran).")]
        public float brakeFullDistance = 0.12f;
        [Tooltip("Après une réception, délai pendant lequel un retour du doigt vers le bas n'enclenche pas le freinage (s).")]
        public float brakeLandingGrace = 0.25f;

        [Header("Figures en l'air")]
        [Tooltip("Déplacement (fraction de hauteur d'écran) pour une rotation maximale.")]
        [Range(0.05f, 0.4f)] public float airRange = 0.12f;
        [Tooltip("Juste après le décollage, la fin du geste de saut est ignorée pendant ce délai (s) : pas de flip involontaire.")]
        public float airGestureGrace = 0.15f;
        public bool invertFlip = false;
        [Tooltip("Temps d'appui immobile (nouveau doigt posé en l'air) avant de déclencher un grab.")]
        public float grabHoldDelay = 0.12f;
        [Tooltip("Mouvement maximal (fraction de hauteur d'écran) toléré pour un appui 'immobile'.")]
        public float grabMaxMovement = 0.03f;
    }
}
