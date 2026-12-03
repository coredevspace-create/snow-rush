using UnityEngine;

namespace SnowRush.Data
{
    /// <summary>Réglages de la caméra de poursuite. Plusieurs profils pourront être proposés dans les paramètres.</summary>
    [CreateAssetMenu(menuName = "Snow Rush/Camera Settings", fileName = "CameraSettings")]
    public sealed class CameraSettings : ScriptableObject
    {
        [Header("Cadrage")]
        [Tooltip("Hauteur du point suivi au-dessus de la planche.")]
        public float targetHeight = 1.1f;
        public float distance = 5.2f;
        public float distanceAtMaxSpeed = 6.4f;
        public float height = 2.1f;
        public float heightAtMaxSpeed = 1.8f;
        [Tooltip("Distance devant le rider vers laquelle la caméra regarde.")]
        public float lookAhead = 6f;

        [Header("Inertie")]
        [Tooltip("Temps de lissage de l'orientation horizontale (s). Plus haut = caméra plus souple.")]
        public float yawSmoothTime = 0.28f;
        [Tooltip("Temps de lissage de la position (s).")]
        public float positionSmoothTime = 0.07f;
        [Tooltip("Lissage vertical au sol / en l'air (s). En l'air la caméra suit plus mollement.")]
        public float verticalSmoothGround = 0.06f;
        public float verticalSmoothAir = 0.3f;

        [Header("Vitesse")]
        public float fov = 60f;
        public float fovAtMaxSpeed = 74f;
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

        [Header("Collisions")]
        public float minHeightAboveGround = 0.8f;
        public LayerMask collisionMask = ~0;
    }
}
