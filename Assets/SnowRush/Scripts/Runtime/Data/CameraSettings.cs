using UnityEngine;

namespace SnowRush.Data
{
    /// <summary>Réglages de la caméra de poursuite. Plusieurs profils pourront être proposés dans les paramètres.</summary>
    [CreateAssetMenu(menuName = "Snow Rush/Camera Settings", fileName = "CameraSettings")]
    public sealed class CameraSettings : ScriptableObject
    {
        [Header("Cadrage")]
        [Tooltip("Hauteur du point suivi au-dessus de la planche.")]
        public float targetHeight = 1.0f;
        public float distance = 4.3f;
        public float distanceAtMaxSpeed = 5.3f;
        public float height = 1.6f;
        public float heightAtMaxSpeed = 1.35f;
        [Tooltip("Distance devant le rider vers laquelle la caméra regarde.")]
        public float lookAhead = 7f;

        [Header("Inertie")]
        [Tooltip("Temps de lissage de l'orientation horizontale (s). Plus haut = caméra plus souple.")]
        public float yawSmoothTime = 0.28f;
        [Tooltip("Temps de lissage de la position (s).")]
        public float positionSmoothTime = 0.07f;
        [Tooltip("Lissage vertical au sol / en l'air (s). En l'air la caméra suit plus mollement.")]
        public float verticalSmoothGround = 0.06f;
        public float verticalSmoothAir = 0.3f;

        [Header("Vitesse")]
        public float fov = 62f;
        public float fovAtMaxSpeed = 78f;
        [Tooltip("Vitesse (m/s) correspondant aux valeurs 'AtMaxSpeed'.")]
        public float referenceMaxSpeed = 28f;

        [Header("Virages et sauts")]
        [Tooltip("Roulis maximal de la caméra dans les virages (degrés).")]
        public float maxRoll = 7f;
        public float rollSmoothing = 5f;
        [Tooltip("Hauteur supplémentaire en l'air pour mieux voir la réception.")]
        public float airExtraHeight = 1.2f;
        public float airExtraDistance = 1.2f;

        [Header("Secousses à la réception")]
        public float landingShakeAmplitude = 0.18f;
        public float landingShakeDuration = 0.35f;
        public float crashShakeAmplitude = 0.4f;
        [Tooltip("Trépidation de la caméra à pleine vitesse (m). 0 = désactivée (option de confort).")]
        public float speedRumble = 0.025f;
        public float speedRumbleFrequency = 18f;

        [Header("Collisions")]
        public float minHeightAboveGround = 0.8f;
        public LayerMask collisionMask = ~0;

        /// <summary>Version des valeurs par défaut : permet à l'outil de génération de mettre à jour un asset ancien.</summary>
        [HideInInspector] public int presetVersion; // 0 = asset créé avant le versionnage.
        public const int CurrentPresetVersion = 2;
    }
}
