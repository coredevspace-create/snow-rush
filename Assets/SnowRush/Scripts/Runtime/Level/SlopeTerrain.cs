using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.Level
{
    /// <summary>
    /// Piste d'essai générée procéduralement : longue pente descendant vers +Z, centre large et
    /// praticable sur toute sa largeur, bords relevés en cuvette, rouleaux et légères irrégularités.
    ///
    /// Sert de "première montagne" pour régler la glisse (Phase 1). Le mode Endless (Phase 2)
    /// réutilisera cette fonction de hauteur par segments raccordés sans couture.
    /// Le mesh est régénéré au chargement (non sauvegardé dans la scène).
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class SlopeTerrain : MonoBehaviour
    {
        [Header("Dimensions")]
        public float length = 1400f;
        public float width = 160f;
        [Tooltip("Pente moyenne (degrés).")]
        [Range(0f, 35f)] public float slopeAngle = 14f;
        [Tooltip("Taille d'une maille (m). Plus petit = relief plus fin mais plus coûteux.")]
        [Range(1f, 6f)] public float cellSize = 2f;

        [Header("Bords")]
        [Tooltip("Largeur de la zone praticable au centre.")]
        public float rideableWidth = 80f;
        public float bankHeight = 18f;

        [Header("Relief")]
        [Tooltip("Longueur plate au départ.")]
        public float startFlatLength = 25f;
        public float rollerAmplitude = 1.1f;
        public float rollerWavelength = 70f;
        public float noiseAmplitude = 0.7f;
        public float noiseScale = 0.025f;
        public int seed = 7;

        private Mesh _mesh;
        private bool _dirty;

        private void OnEnable() => Generate();
        private void OnValidate() => _dirty = true;

        private void Update()
        {
            if (_dirty) Generate();
        }

        /// <summary>Hauteur locale du terrain au point (x, z) en coordonnées locales.</summary>
        public float Height(float x, float z)
        {
            float tan = Mathf.Tan(slopeAngle * Mathf.Deg2Rad);
            float ramp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, startFlatLength * 2f, z));
            float baseH = -Mathf.Max(0f, z) * tan * Mathf.Lerp(0.3f, 1f, ramp);

            float roller = rollerAmplitude * Mathf.Sin(z / rollerWavelength * Mathf.PI * 2f) * ramp;
            float noise = (Mathf.PerlinNoise(x * noiseScale + seed * 17.3f, z * noiseScale + seed * 3.1f) - 0.5f) * 2f * noiseAmplitude;

            float halfFlat = rideableWidth * 0.5f;
            float halfWidth = width * 0.5f;
            float t = Mathf.Clamp01((Mathf.Abs(x) - halfFlat) / Mathf.Max(1f, halfWidth - halfFlat));
            float bank = bankHeight * t * t;

            return baseH + roller + noise + bank;
        }

        /// <summary>Point du terrain en coordonnées monde.</summary>
        public Vector3 SampleWorld(float localX, float localZ)
            => transform.TransformPoint(new Vector3(localX, Height(localX, localZ), localZ));

        public Vector3 NormalWorld(float localX, float localZ)
        {
            const float e = 0.25f;
            float dx = Height(localX + e, localZ) - Height(localX - e, localZ);
            float dz = Height(localX, localZ + e) - Height(localX, localZ - e);
            return transform.TransformDirection(new Vector3(-dx, 2f * e, -dz).normalized);
        }

        public void Generate()
        {
            _dirty = false;
            int nx = Mathf.Max(2, Mathf.CeilToInt(width / cellSize) + 1);
            int nz = Mathf.Max(2, Mathf.CeilToInt(length / cellSize) + 1);
            var verts = new Vector3[nx * nz];
            var uvs = new Vector2[nx * nz];
            var tris = new int[(nx - 1) * (nz - 1) * 6];

            for (int iz = 0; iz < nz; iz++)
            {
                float z = Mathf.Min(iz * cellSize, length);
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = -width * 0.5f + Mathf.Min(ix * cellSize, width);
                    int i = iz * nx + ix;
                    verts[i] = new Vector3(x, Height(x, z), z);
                    uvs[i] = new Vector2(x / 6f, z / 6f);
                }
            }

            int t = 0;
            for (int iz = 0; iz < nz - 1; iz++)
            {
                for (int ix = 0; ix < nx - 1; ix++)
                {
                    int a = iz * nx + ix, b = a + 1, c = a + nx, d = c + 1;
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            }

            if (_mesh == null)
            {
                _mesh = new Mesh { name = "SlopeTerrain (generated)", hideFlags = HideFlags.DontSave };
            }
            _mesh.Clear();
            _mesh.indexFormat = verts.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            _mesh.vertices = verts;
            _mesh.uv = uvs;
            _mesh.triangles = tris;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = _mesh;
            var col = GetComponent<MeshCollider>();
            col.sharedMesh = null;
            col.sharedMesh = _mesh;

        }

        private void OnDestroy()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
        }
    }
}
