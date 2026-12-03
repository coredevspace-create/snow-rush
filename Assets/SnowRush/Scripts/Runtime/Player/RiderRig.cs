using UnityEngine;

namespace SnowRush.Player
{
    public enum Stance
    {
        /// <summary>Pied gauche devant.</summary>
        Regular = 1,
        /// <summary>Pied droit devant.</summary>
        Goofy = -1,
    }

    /// <summary>
    /// Références et proportions du squelette du rider.
    ///
    /// Hiérarchie (toutes les rotations procédurales passent par ces pivots) :
    ///   Visual (ce composant)
    ///   └ LeanRoot      : inclinaison dans les virages, tangage en vol (pivot au contact planche/neige)
    ///     └ TrickPivot  : spins et flips (pivot au centre de gravité)
    ///       └ BodyRoot  : orientation switch ; contient planche, corps et membres
    ///
    /// ASSET PROVISOIRE : le corps est construit en primitives par <see cref="PlaceholderRiderBuilder"/>.
    /// Le modèle définitif (mesh skinné + Animator) remplacera les segments en conservant
    /// LeanRoot / TrickPivot / BodyRoot, et la personnalisation (Phase 3) s'appuiera sur ces points d'attache.
    /// </summary>
    public sealed class RiderRig : MonoBehaviour
    {
        [Header("Pivots")]
        public Transform leanRoot;
        public Transform trickPivot;
        public Transform bodyRoot;

        [Header("Équipement")]
        public Transform board;
        public Transform helmet;
        public Transform backpack;

        [Header("Corps")]
        public Transform hips;
        public Transform torso;
        public Transform head;
        public Transform frontThigh, frontShin, backThigh, backShin;
        public Transform frontUpperArm, frontForearm, backUpperArm, backForearm;
        public Transform frontHand, backHand;

        [Header("Proportions (m)")]
        public Stance stance = Stance.Regular;
        public float centerOfMassHeight = 0.85f;
        public float footOffset = 0.26f;
        public float boardThickness = 0.03f;
        public float thighLength = 0.44f;
        public float shinLength = 0.44f;
        public float torsoLength = 0.52f;
        public float shoulderHalfWidth = 0.2f;
        public float upperArmLength = 0.29f;
        public float forearmLength = 0.27f;
        public float limbRadius = 0.075f;
        public float armRadius = 0.06f;

        /// <summary>+1 en regular (le rider regarde vers +X), -1 en goofy.</summary>
        public float FacingSign => (float)stance;
    }
}
