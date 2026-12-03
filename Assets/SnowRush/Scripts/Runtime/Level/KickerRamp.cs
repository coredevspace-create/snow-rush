using UnityEngine;

namespace SnowRush.Level
{
    /// <summary>
    /// Tremplin paramétrable (taille, hauteur, angle) qui génère son mesh et son collider.
    /// Placé avec la même inclinaison que la pente, il fait décoller le rider naturellement.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-500)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class KickerRamp : MonoBehaviour
    {
        public float width = 6f;
        public float length = 7f;
        public float height = 2f;

        private Mesh _mesh;
        private bool _dirty;

        /// <summary>Angle de décollage par rapport à la pente (degrés).</summary>
        public float TakeoffAngle => Mathf.Atan2(2f * height, length) * Mathf.Rad2Deg;

        private void OnEnable() => Build();
        private void OnValidate() => _dirty = true;

        private void Update()
        {
            if (_dirty) Build();
        }

        public void Build()
        {
            _dirty = false;
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
            }
            _mesh = ProceduralMeshes.Kicker(width, length, height);
            _mesh.hideFlags = HideFlags.DontSave;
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
