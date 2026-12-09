using UnityEngine;

namespace SnowRush.Data
{
    /// <summary>
    /// Réglages de la caméra de poursuite (modifiables en Play Mode dans l'asset Camera_Default).
    /// Cadrage visé : rider vu de dos, assez grand, dans la partie basse de l'écran ; la piste devant reste visible.
    /// </summary>
    [CreateAssetMenu(menuName = "Snow Rush/Camera Settings", fileName = "CameraSettings")]
    public sealed class CameraSettings : ScriptableObject
    {
        [Header("Cadrage")]
        [Tooltip("Hauteur du point suivi au-dessus de la planche (bassin du rider).")]
        public float targetHeight = 0.85f;
        [Tooltip("Distance horizontale derrière le point suivi, à l'arrêt et à pleine vitesse.")]
        public float distance = 3.6f;
        public float distanceAtMaxSpeed = 4.1f;
        [Tooltip("Hauteur de la caméra au-dessus du point suivi, à l'arrêt et à pleine vitesse.")]
        public float height = 1.2f;
        public float heightAtMaxSpeed = 1.1f;
        [Tooltip("Position verticale du point suivi à l'écran (0 = haut, 1 = bas). Plus haut = rider plus bas à l'écran.")]
        [Range(0.5f, 0.9f)] public float riderScreenY = 0.72f;
        [Tooltip("Part de la pente que suit le regard (0 = regard fixe par rapport au rider, 1 = parallèle à la pente). " +
                 "Plus haut = on voit plus de piste devant, le rider remonte à l'écran.")]
        [Range(0f, 1f)] public float slopeLookDown = 0.3f;
        [Tooltip("Rapidité du lissage de l'inclinaison verticale du regard (1/s).")]
        public float pitchSmoothing = 5f;

        [Header("Inertie")]
        [Tooltip("Temps de lissage de l'orientation horizontale (s). Plus haut = caméra plus souple.")]
        public float yawSmoothTime = 0.28f;
        [Tooltip("Temps de lissage de la position autour du rider (s). Ne dépend pas de la vitesse : pas de retard à 80 km/h.")]
        public float positionSmoothTime = 0.12f;
        [Tooltip("Lissage vertical au sol / en l'air (s). En l'air la caméra suit plus mollement.")]
        public float verticalSmoothGround = 0.06f;
        public float verticalSmoothAir = 0.3f;

        [Header("Vitesse")]
        public float fov = 56f;
        public float fovAtMaxSpeed = 64f;
        [Tooltip("Vitesse (m/s) correspondant aux valeurs 'AtMaxSpeed' (plafond de vitesse de la descente).")]
        public float referenceMaxSpeed = 23.5f;

        [Header("Virages et sauts")]
        [Tooltip("Roulis maximal de la caméra dans les virages (degrés).")]
        public float maxRoll = 6f;
        public float rollSmoothing = 5f;
        [Tooltip("Hauteur et distance supplémentaires en l'air pour mieux voir la réception.")]
        public float airExtraHeight = 0.8f;
        public float airExtraDistance = 0.8f;
        [Tooltip("Position verticale du rider à l'écran pendant un saut (0,5 = centre) : on voit ses figures.")]
        [Range(0.4f, 0.8f)] public float airScreenY = 0.56f;
        [Tooltip("Écart vertical le plus grand entre la hauteur suivie et le rider (m), au sol puis en l'air : même en " +
                 "retombant vite après un tremplin, le rider ne sort jamais du cadre.")]
        public float maxVerticalLagGround = 0.35f;
        public float maxVerticalLagAir = 0.6f;

        [Header("Chute")]
        [Tooltip("Pendant une chute, la caméra garde son cap, recule et monte pour regarder le rider glisser.")]
        public float crashDistance = 4.6f;
        public float crashHeight = 2.2f;
        [Tooltip("Hauteur du point suivi pendant la chute (le rider est au sol).")]
        public float crashTargetHeight = 0.5f;
        [Range(0.4f, 0.8f)] public float crashScreenY = 0.6f;
        [Tooltip("Durée de la transition vers le cadrage de chute (s).")]
        public float crashBlendTime = 0.45f;
        public float crashVerticalSmooth = 0.25f;
        [Tooltip("Écart vertical le plus grand entre la hauteur suivie et le rider pendant une chute (m).")]
        public float crashMaxVerticalLag = 1.2f;

        [Header("Secousses")]
        public float landingShakeAmplitude = 0.14f;
        public float landingShakeDuration = 0.35f;
        public float crashShakeAmplitude = 0.2f;
        [Tooltip("Trépidation de la caméra à pleine vitesse (m). 0 = désactivée (option de confort).")]
        public float speedRumble = 0.02f;
        public float speedRumbleFrequency = 18f;

        [Header("Collisions")]
        [Tooltip("Rayon de la sphère qui empêche la caméra d'entrer dans le relief, les rochers et les tremplins.")]
        public float collisionRadius = 0.3f;
        [Tooltip("Distance minimale entre la caméra et le point suivi quand un obstacle la rapproche.")]
        public float minDistance = 1.2f;
        [Tooltip("Temps pour reprendre la distance normale une fois l'obstacle passé (s). Le rapprochement est immédiat.")]
        public float releaseSmoothTime = 0.35f;
        public float minHeightAboveGround = 0.9f;
        public LayerMask collisionMask = ~0;

        /// <summary>Version des valeurs par défaut : permet à l'outil de génération de mettre à jour un asset ancien.</summary>
        [HideInInspector] public int presetVersion; // 0 = asset créé avant le versionnage.
        public const int CurrentPresetVersion = 4;
    }
}
