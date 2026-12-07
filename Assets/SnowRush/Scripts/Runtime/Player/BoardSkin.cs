using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Planche du rider aux couleurs choisies en personnalisation : remplace le plateau en primitives par une vraie
    /// forme de snowboard (<see cref="BoardMesh"/>) et y applique le design Resources/UI/Boards/boardtex_&lt;id&gt;.
    /// </summary>
    public sealed class BoardSkin : MonoBehaviour
    {
        private static readonly string[] PrimitiveParts = { "Deck", "Nose", "Tail", "Stripe" };

        [Tooltip("Rider à habiller (trouvé automatiquement dans les enfants si vide).")]
        [SerializeField] private RiderRig rig;

        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Material _top;
        private Material _base;
        private string _current;

        /// <summary>Planche actuellement affichée.</summary>
        public string Current => _current;

        public void Apply(string boardId)
        {
            if (string.IsNullOrEmpty(boardId) || boardId == _current) return;
            if (!EnsureBuilt()) return;
            var texture = Resources.Load<Texture2D>("UI/Boards/boardtex_" + boardId);
            if (texture == null)
            {
                Debug.LogWarning("[SnowRush] Design de planche introuvable : Resources/UI/Boards/boardtex_" + boardId);
                return;
            }
            _top.mainTexture = texture;
            _current = boardId;
        }

        private bool EnsureBuilt()
        {
            if (_renderer != null) return true;
            if (rig == null) rig = GetComponentInChildren<RiderRig>(true);
            if (rig == null || rig.board == null) return false;

            Renderer deck = null;
            foreach (var part in PrimitiveParts)
            {
                var t = rig.board.Find(part);
                if (t == null) continue;
                var r = t.GetComponent<Renderer>();
                if (r == null) continue;
                if (part == "Deck") deck = r;
                r.enabled = false;
            }

            var go = new GameObject("BoardSkin");
            go.transform.SetParent(rig.board, false);
            _mesh = BoardMesh.Create(rig.boardThickness);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = go.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            var template = deck != null ? deck.sharedMaterial : null;
            if (template != null)
            {
                _top = new Material(template) { name = "Board_Top (runtime)" };
            }
            else
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                _top = new Material(shader) { name = "Board_Top (runtime)" };
            }
            _top.color = Color.white;
            if (_top.HasProperty("_Smoothness")) _top.SetFloat("_Smoothness", 0.6f);
            _base = new Material(_top) { name = "Board_Base (runtime)", mainTexture = null, color = new Color(0.07f, 0.08f, 0.1f) };
            _renderer.sharedMaterials = new[] { _top, _base };
            return true;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_top != null) Destroy(_top);
            if (_base != null) Destroy(_base);
        }
    }
}
