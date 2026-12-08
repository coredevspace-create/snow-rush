using System.Collections.Generic;
using SnowRush.Level;
using SnowRush.Player;
using SnowRush.Simulation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Projecteurs de piste dans la scène générée : matériaux et maillages (construits par code, aucun modèle à
    /// télécharger), mâts de la Descente, mât modèle de la piste Sans fin et gestionnaire <see cref="Floodlights"/>.
    /// Les mâts sont posés par paires tous les 50 m, 3,2 m au-delà de la zone praticable (derrière les filets), avec les
    /// mêmes réglages que la piste Sans fin (<see cref="EndlessCourseConfig"/>).
    /// </summary>
    internal static class FloodlightBuilder
    {
        private const string MeshFolder = SnowRushProjectSetup.Root + "/Art/Placeholder/Meshes";
        /// <summary>Faisceau dessiné : il s'efface avant le sol (la lampe vise un point à environ 31 m).</summary>
        private const float BeamLength = 26f, BeamTopRadius = 0.3f, BeamBottomRadius = 7f;
        /// <summary>Sapins et rochers tenus à l'écart des mâts (m).</summary>
        public const float TreeClearance = 6f, RockClearance = 4f;

        /// <summary>Ce qu'il faut pour construire un mât. Faisceau et halo absents si leur shader ne compile pas.</summary>
        public sealed class Kit
        {
            public Mesh Mast, Beam, Glow;
            public Material Metal, Lens, BeamMaterial, GlowMaterial;
        }

        /// <summary>Emplacement d'un mât : position sur la piste et côté (-1 à gauche, +1 à droite).</summary>
        public struct Spot
        {
            public float X, Z;
            public int Side;
        }

        public static Kit CreateKit()
        {
            EditorFolders.Ensure(MeshFolder);
            EditorFolders.Ensure(PlaceholderMaterials.Folder);
            var kit = new Kit
            {
                Mast = SaveMesh(FloodlightMeshes.Mast(), MeshFolder + "/Floodlight_Mast.asset"),
                Beam = SaveMesh(FloodlightMeshes.Cone(BeamLength, BeamTopRadius, BeamBottomRadius), MeshFolder + "/Floodlight_Beam.asset"),
                Glow = SaveMesh(FloodlightMeshes.GlowQuad(), MeshFolder + "/Floodlight_Glow.asset"),
                Metal = LitMaterial("Floodlight_Metal", new Color(0.36f, 0.38f, 0.41f), 0.45f, 0.7f),
                Lens = UnlitMaterial("Floodlight_Lens", new Color(0.3f, 0.32f, 0.35f)),
                BeamMaterial = EffectMaterials.LightCone(),
                GlowMaterial = EffectMaterials.LampGlow(),
            };
            AssetDatabase.SaveAssets();
            return kit;
        }

        /// <summary>Mâts de la Descente : paires tous les 50 m, sauf près de l'arche d'arrivée.</summary>
        public static List<Spot> DescenteSpots(SlopeTerrain terrain, float finishZ)
        {
            var c = new EndlessCourseConfig();
            var spots = new List<Spot>();
            float x = terrain.rideableWidth * 0.5f + c.LightEdgeOffset;
            for (float z = c.LightStart; z < terrain.length - 30f; z += c.LightSpacing)
            {
                if (Mathf.Abs(z - finishZ) < 15f) continue; // les mâts de l'arche d'arrivée sont déjà là
                spots.Add(new Spot { X = -x, Z = z, Side = -1 });
                spots.Add(new Spot { X = x, Z = z, Side = 1 });
            }
            return spots;
        }

        /// <summary>Vrai si (x, z) est à moins de <paramref name="clearance"/> m d'un mât.</summary>
        public static bool NearMast(List<Spot> spots, float x, float z, float clearance)
        {
            if (spots == null) return false;
            float r2 = clearance * clearance;
            foreach (var s in spots)
            {
                float dx = s.X - x, dz = s.Z - z;
                if (dx * dx + dz * dz < r2) return true;
            }
            return false;
        }

        /// <summary>Mâts de la Descente (objets statiques : regroupés au rendu).</summary>
        public static GameObject BuildDescente(SlopeTerrain terrain, Kit kit, List<Spot> spots)
        {
            var parent = new GameObject("Floodlights").transform;
            int index = 0;
            foreach (var s in spots)
            {
                Vector3 ground = terrain.SampleWorld(s.X, s.Z) - Vector3.up * 0.15f;
                var rotation = Quaternion.Euler(0f, s.Side < 0 ? 0f : 180f, 0f);
                // Hauteur du sol au point visé, dans le repère du mât : le faisceau vise la flaque.
                float poolX = s.X - s.Side * FloodlightMast.DefaultLightPoint.x;
                float targetY = terrain.SampleWorld(poolX, s.Z).y - ground.y;
                var go = CreateMast(kit, parent, $"Floodlight_{index++:00}", ground, rotation, targetY);
                go.isStatic = true;
            }
            return parent.gameObject;
        }

        /// <summary>Mât modèle de la piste Sans fin : inactif, copié par la piste (sol supposé plat jusqu'à la flaque).</summary>
        public static GameObject Template(Transform parent, Kit kit)
        {
            var go = CreateMast(kit, parent, "Floodlight (modèle)", parent.position, Quaternion.identity, 0f);
            go.SetActive(false);
            return go;
        }

        /// <summary>Gestionnaire : allume les projecteurs la nuit (cycle jour/nuit), choisit les mâts proches.</summary>
        public static Floodlights BuildManager(DayNightCycle cycle, Kit kit)
        {
            var go = new GameObject("FloodlightControl");
            var lights = go.AddComponent<Floodlights>();
            var so = new SerializedObject(lights);
            so.FindProperty("cycle").objectReferenceValue = cycle;
            so.FindProperty("lensMaterial").objectReferenceValue = kit.Lens;
            so.ApplyModifiedPropertiesWithoutUndo();
            return lights;
        }

        // ------------------------------------------------------------------ Construction d'un mât

        private static GameObject CreateMast(Kit kit, Transform parent, string name, Vector3 position, Quaternion rotation, float targetY)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.GetComponent<MeshFilter>().sharedMesh = kit.Mast;
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { kit.Metal, kit.Lens };

            // Le mât arrête le rider comme un sapin (la caméra le traverse sans à-coup : il est fin).
            var col = go.AddComponent<CapsuleCollider>();
            col.direction = 1;
            col.center = new Vector3(0f, FloodlightMeshes.Height * 0.5f, 0f);
            col.height = FloodlightMeshes.Height;
            col.radius = 0.3f;
            go.AddComponent<Obstacle>().blocksCamera = false;

            var mast = go.AddComponent<FloodlightMast>();
            Vector3 lens = FloodlightMeshes.LensCenter;
            Renderer beam = null, glow = null;
            if (kit.BeamMaterial != null)
            {
                Vector3 target = new Vector3(mast.lightPoint.x, targetY, 0f);
                var b = Part(go.transform, "Beam", kit.Beam, kit.BeamMaterial, lens);
                b.transform.localRotation = Quaternion.FromToRotation(Vector3.down, (target - lens).normalized);
                beam = b;
            }
            if (kit.GlowMaterial != null)
                glow = Part(go.transform, "Glow", kit.Glow, kit.GlowMaterial, lens + FloodlightMeshes.LampDown * 0.15f);
            mast.SetParts(beam, glow);
            return go;
        }

        /// <summary>Faisceau ou halo : non éclairé, sans ombre, éteint (le jeu l'allume la nuit).</summary>
        private static MeshRenderer Part(Transform parent, string name, Mesh mesh, Material material, Vector3 localPosition)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.enabled = false;
            return r;
        }

        // ------------------------------------------------------------------ Assets

        /// <summary>Enregistre le maillage (remplace le contenu d'une version précédente en gardant la référence).</summary>
        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Material LitMaterial(string name, Color color, float smoothness, float metallic)
        {
            var mat = LoadOrCreate(name, Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Vitre : non éclairée, sa couleur (HDR la nuit) est réglée par <see cref="Floodlights"/>.</summary>
        private static Material UnlitMaterial(string name, Color color)
        {
            var mat = LoadOrCreate(name, Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreate(string name, Shader shader)
        {
            string path = $"{PlaceholderMaterials.Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }
            return mat;
        }
    }
}
