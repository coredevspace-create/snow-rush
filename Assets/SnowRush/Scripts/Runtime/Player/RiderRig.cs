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

        /// <summary>Segments du corps provisoire en primitives (la planche n'en fait pas partie).</summary>
        public Transform[] PlaceholderBodyParts => new[]
        {
            hips, torso, head, frontThigh, frontShin, backThigh, backShin,
            frontUpperArm, frontForearm, backUpperArm, backForearm, frontHand, backHand,
        };

        /// <summary>Vrai si le corps provisoire a été masqué (au profit d'un personnage 3D).</summary>
        public bool PlaceholderBodyHidden => hips != null && !hips.gameObject.activeSelf;

        /// <summary>
        /// Affiche ou masque le corps provisoire. En masquant, un segment qui contient le personnage 3D
        /// (<paramref name="model"/>) ou qui en fait partie est laissé tel quel.
        /// </summary>
        public void SetPlaceholderBodyVisible(bool visible, Transform model = null)
        {
            foreach (var part in PlaceholderBodyParts)
            {
                if (part == null) continue;
                if (!visible && model != null && (part.IsChildOf(model) || model.IsChildOf(part))) continue;
                part.gameObject.SetActive(visible);
            }
        }

        private void Start()
        {
            // Filet de sécurité : le corps provisoire a été masqué pour un personnage 3D qui n'est pas prêt
            // (fichier supprimé ou renommé, avatar non humanoïde...). Plutôt qu'une planche sans rider,
            // on réaffiche le corps provisoire et on le signale.
            if (!PlaceholderBodyHidden) return;
            foreach (var character in GetComponentsInChildren<HumanoidRiderPose>())
                if (character.IsReady) return;
            SetPlaceholderBodyVisible(true);
            Debug.LogWarning("[SnowRush] Personnage 3D du rider introuvable ou inutilisable : corps provisoire affiché. " +
                             "Relancez Snow Rush > Setup > 2. Générer la scène d'essai.", this);
        }
    }
}
