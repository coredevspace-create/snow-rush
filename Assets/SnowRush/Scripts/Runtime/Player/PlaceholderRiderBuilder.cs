using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>Matériaux utilisés par le rider provisoire. La personnalisation les remplacera.</summary>
    [System.Serializable]
    public struct RiderAppearance
    {
        public Material board;
        public Material boardAccent;
        public Material jacket;
        public Material jacketAccent;
        public Material pants;
        public Material helmet;
        public Material goggles;
        public Material gloves;
        public Material backpack;
    }

    /// <summary>
    /// Construit un rider PROVISOIRE à partir de primitives Unity (capsules, sphères, cubes).
    /// Objectif : valider la glisse, la caméra et la lisibilité des poses avant l'arrivée des
    /// modèles 3D définitifs. Utilisable en éditeur (génération de scène) comme en jeu.
    /// </summary>
    public static class PlaceholderRiderBuilder
    {
        public static RiderRig Build(Transform parent, RiderAppearance look, Stance stance = Stance.Regular)
        {
            var visual = new GameObject("Visual (placeholder)");
            visual.transform.SetParent(parent, false);
            var rig = visual.AddComponent<RiderRig>();
            rig.stance = stance;

            rig.leanRoot = NewChild("LeanRoot", visual.transform, Vector3.zero);
            rig.trickPivot = NewChild("TrickPivot", rig.leanRoot, new Vector3(0f, rig.centerOfMassHeight, 0f));
            rig.bodyRoot = NewChild("BodyRoot", rig.trickPivot, new Vector3(0f, -rig.centerOfMassHeight, 0f));

            // --- Planche : partie centrale + spatules arrondies.
            rig.board = NewChild("Board", rig.bodyRoot, new Vector3(0f, rig.boardThickness * 0.5f, 0f));
            Prim(PrimitiveType.Cube, "Deck", rig.board, Vector3.zero, Quaternion.identity, new Vector3(0.27f, rig.boardThickness, 1.22f), look.board);
            Prim(PrimitiveType.Cylinder, "Nose", rig.board, new Vector3(0f, 0.012f, 0.61f), Quaternion.Euler(-12f, 0f, 0f), new Vector3(0.27f, rig.boardThickness * 0.5f, 0.3f), look.board);
            Prim(PrimitiveType.Cylinder, "Tail", rig.board, new Vector3(0f, 0.012f, -0.61f), Quaternion.Euler(12f, 0f, 0f), new Vector3(0.27f, rig.boardThickness * 0.5f, 0.3f), look.board);
            Prim(PrimitiveType.Cube, "Stripe", rig.board, new Vector3(0f, rig.boardThickness * 0.52f, 0f), Quaternion.identity, new Vector3(0.12f, 0.004f, 1.0f), look.boardAccent);
            Prim(PrimitiveType.Cube, "BindingFront", rig.board, new Vector3(0f, 0.04f, rig.footOffset), Quaternion.Euler(0f, 15f, 0f), new Vector3(0.24f, 0.06f, 0.12f), look.gloves);
            Prim(PrimitiveType.Cube, "BindingBack", rig.board, new Vector3(0f, 0.04f, -rig.footOffset), Quaternion.Euler(0f, -10f, 0f), new Vector3(0.24f, 0.06f, 0.12f), look.gloves);

            // --- Corps : segments positionnés chaque frame par RiderPoseAnimator.
            rig.hips = Prim(PrimitiveType.Sphere, "Hips", rig.bodyRoot, new Vector3(0f, 0.8f, 0f), Quaternion.identity, new Vector3(0.3f, 0.22f, 0.36f), look.pants).transform;
            rig.torso = Prim(PrimitiveType.Capsule, "Torso", rig.bodyRoot, new Vector3(0f, 1.1f, 0f), Quaternion.identity, new Vector3(0.36f, 0.32f, 0.44f), look.jacket).transform;
            Prim(PrimitiveType.Cube, "JacketStripe", rig.torso, new Vector3(0f, 0.15f, 0f), Quaternion.identity, new Vector3(1.02f, 0.18f, 1.02f), look.jacketAccent);
            rig.backpack = Prim(PrimitiveType.Cube, "Backpack", rig.torso, new Vector3(-0.55f, 0.05f, 0f), Quaternion.identity, new Vector3(0.45f, 0.95f, 0.7f), look.backpack).transform;

            rig.head = NewChild("Head", rig.bodyRoot, new Vector3(0f, 1.6f, 0f));
            rig.helmet = Prim(PrimitiveType.Sphere, "Helmet", rig.head, Vector3.zero, Quaternion.identity, new Vector3(0.25f, 0.26f, 0.27f), look.helmet).transform;
            Prim(PrimitiveType.Cube, "Goggles", rig.head, new Vector3(0.105f, -0.01f, 0f), Quaternion.identity, new Vector3(0.06f, 0.08f, 0.2f), look.goggles);
            Prim(PrimitiveType.Cube, "Mask", rig.head, new Vector3(0.08f, -0.1f, 0f), Quaternion.identity, new Vector3(0.09f, 0.07f, 0.16f), look.jacketAccent);

            rig.frontThigh = Limb("FrontThigh", rig.bodyRoot, look.pants);
            rig.frontShin = Limb("FrontShin", rig.bodyRoot, look.pants);
            rig.backThigh = Limb("BackThigh", rig.bodyRoot, look.pants);
            rig.backShin = Limb("BackShin", rig.bodyRoot, look.pants);
            rig.frontUpperArm = Limb("FrontUpperArm", rig.bodyRoot, look.jacket);
            rig.frontForearm = Limb("FrontForearm", rig.bodyRoot, look.jacket);
            rig.backUpperArm = Limb("BackUpperArm", rig.bodyRoot, look.jacket);
            rig.backForearm = Limb("BackForearm", rig.bodyRoot, look.jacket);
            rig.frontHand = Prim(PrimitiveType.Sphere, "FrontHand", rig.bodyRoot, Vector3.zero, Quaternion.identity, Vector3.one * 0.11f, look.gloves).transform;
            rig.backHand = Prim(PrimitiveType.Sphere, "BackHand", rig.bodyRoot, Vector3.zero, Quaternion.identity, Vector3.one * 0.11f, look.gloves).transform;

            visual.AddComponent<RiderPoseAnimator>();
            return rig;
        }

        private static Transform NewChild(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static Transform Limb(string name, Transform parent, Material mat)
            => Prim(PrimitiveType.Capsule, name, parent, Vector3.zero, Quaternion.identity, Vector3.one * 0.1f, mat).transform;

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos,
                                       Quaternion localRot, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            // Le rider n'a pas de collider : la physique de glisse est entièrement simulée.
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }
    }
}
