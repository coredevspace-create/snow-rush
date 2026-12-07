using System.Collections.Generic;
using SnowRush.Core;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Traces de planche persistantes : un ruban posé sur la neige suit le point de contact de la planche et reste
    /// en place pendant toute la descente (jusqu'à une longueur maximale qui dépend de la qualité graphique ;
    /// au-delà, les plus anciens morceaux sont réutilisés). Fine en carving, large en dérapage ou freinage.
    /// Le ruban est découpé en morceaux de <see cref="PointsPerChunk"/> points (un maillage chacun, réutilisés) :
    /// seul le morceau en cours est mis à jour, les autres ne coûtent qu'un appel de rendu s'ils sont visibles.
    /// Matériau : shader « SnowRush/Board Trail » (assombrit la neige). Effacées à chaque nouveau départ.
    /// </summary>
    public sealed class BoardTrails : MonoBehaviour
    {
        public const int PointsPerChunk = 128;

        [SerializeField] private PlayerController player;
        [SerializeField] private Material material;

        [Header("Forme")]
        [Tooltip("Distance entre deux points du ruban (m).")]
        [SerializeField] private float spacing = 0.35f;
        [Tooltip("Largeur en carving et en dérapage complet (m).")]
        [SerializeField] private float carveWidth = 0.3f;
        [SerializeField] private float skidWidth = 0.95f;
        [Tooltip("Hauteur du ruban au-dessus de la neige (m), contre le scintillement.")]
        [SerializeField] private float lift = 0.015f;
        [Tooltip("Longueur du fondu au début d'une trace (m).")]
        [SerializeField] private float fadeInLength = 1.5f;

        [Header("Longueur gardée selon la qualité (m) : BASSE, MOYENNE, HAUTE")]
        [SerializeField] private float[] maxLength = { 250f, 700f, 1600f };

        private sealed class Chunk
        {
            public GameObject Go;
            public Mesh Mesh;
            public readonly List<Vector3> Vertices = new List<Vector3>(PointsPerChunk * 2 + 2);
            public readonly List<Color32> Colors = new List<Color32>(PointsPerChunk * 2 + 2);
            public readonly List<Vector2> Uvs = new List<Vector2>(PointsPerChunk * 2 + 2);
            public readonly List<int> Indices = new List<int>(PointsPerChunk * 6 + 6);
            public int Points;
        }

        private readonly List<Chunk> _chunks = new List<Chunk>();
        private readonly Queue<Chunk> _free = new Queue<Chunk>();
        private Chunk _current;
        private Transform _root;

        private bool _stroke;          // une trace est en cours (planche au sol)
        private float _strokeLength;   // longueur depuis le début de la trace (fondu d'entrée)
        private Vector3 _lastPoint;
        private Vector3 _lastLeft, _lastRight;
        private Color32 _lastColor;
        private int _strokeStartInChunk = -1;

        public Material Material { get => material; set => material = value; }

        private void Awake()
        {
            if (player == null) player = GetComponentInParent<PlayerController>();
            // Les traces restent dans le monde : elles ne suivent pas le rider.
            _root = new GameObject("BoardTrails (traces)").transform;
        }

        private void OnEnable()
        {
            if (player == null) return;
            player.Respawned += EndStroke;
            player.Restarted += Clear;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.Respawned -= EndStroke;
            player.Restarted -= Clear;
        }

        private void OnDestroy()
        {
            foreach (var c in _chunks) Destroy(c.Mesh);
            foreach (var c in _free) Destroy(c.Mesh);
            if (_root != null) Destroy(_root.gameObject);
        }

        /// <summary>Efface toutes les traces (nouveau départ).</summary>
        public void Clear()
        {
            EndStroke();
            foreach (var c in _chunks) Recycle(c);
            _chunks.Clear();
            _current = null;
        }

        private void LateUpdate()
        {
            if (player == null || player.Simulation == null || material == null) return;
            var sim = player.Simulation;
            if (sim.Phase != RiderPhase.Grounded)
            {
                if (_stroke) EndStroke();
                return;
            }

            Vector3 normal = sim.GroundNormal.ToUnity();
            Vector3 point = player.RenderPosition + normal * lift;
            Vector3 travel = Vector3.ProjectOnPlane(player.Velocity, normal);
            if (travel.sqrMagnitude < 0.25f) travel = Vector3.ProjectOnPlane(transform.forward, normal);
            if (travel.sqrMagnitude < 1e-4f) return;
            Vector3 side = Vector3.Cross(normal, travel.normalized).normalized;

            float skid = Mathf.Clamp01(Mathf.Max(sim.SkidIntensity, sim.BrakeIntensity));
            float halfWidth = 0.5f * Mathf.Lerp(carveWidth, skidWidth, skid);
            float depth = sim.Surface == SurfaceKind.Powder ? 1f : (sim.Surface == SurfaceKind.Ice ? 0.35f : 0.8f);

            if (!_stroke)
            {
                BeginStroke(point, side, halfWidth);
                return;
            }

            float step = Vector3.Distance(point, _lastPoint);
            if (step > 4f) { EndStroke(); return; } // téléportation (réapparition) : on ne relie pas
            if (step < spacing) return;

            _strokeLength += step;
            float alpha = depth * Mathf.Clamp01(_strokeLength / Mathf.Max(0.01f, fadeInLength));
            AddPoint(point, side, halfWidth, alpha);
        }

        private void BeginStroke(Vector3 point, Vector3 side, float halfWidth)
        {
            _stroke = true;
            _strokeLength = 0f;
            _strokeStartInChunk = -1;
            AddPoint(point, side, halfWidth, 0f);
        }

        /// <summary>Termine la trace en cours (décollage, chute, réapparition).</summary>
        private void EndStroke()
        {
            if (_stroke && _current != null && _current.Points > 0)
            {
                // Fondu de sortie : le dernier point devient transparent.
                int v = _current.Colors.Count - 2;
                var c = _current.Colors[v];
                c.a = 0;
                _current.Colors[v] = c;
                _current.Colors[v + 1] = c;
                Upload(_current);
            }
            _stroke = false;
            _strokeStartInChunk = -1;
        }

        private void AddPoint(Vector3 point, Vector3 side, float halfWidth, float alpha)
        {
            if (_current == null || _current.Points >= PointsPerChunk)
            {
                bool continueStroke = _stroke && _current != null && _strokeStartInChunk >= 0;
                _current = NextChunk();
                _strokeStartInChunk = -1;
                if (continueStroke)
                {
                    // Le nouveau morceau reprend le dernier point du précédent : pas de trou entre les deux.
                    AppendVertices(_current, _lastLeft, _lastRight, _lastColor);
                    _strokeStartInChunk = 0;
                }
            }

            var color = new Color32(184, 201, 230, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
            Vector3 left = point - side * halfWidth;
            Vector3 right = point + side * halfWidth;
            AppendVertices(_current, left, right, color);

            int index = _current.Points - 1;
            if (_strokeStartInChunk < 0) _strokeStartInChunk = index;
            else if (index > _strokeStartInChunk)
            {
                int a = (index - 1) * 2, b = index * 2;
                _current.Indices.Add(a); _current.Indices.Add(a + 1); _current.Indices.Add(b);
                _current.Indices.Add(b); _current.Indices.Add(a + 1); _current.Indices.Add(b + 1);
            }
            Upload(_current);

            _lastPoint = point;
            _lastLeft = left;
            _lastRight = right;
            _lastColor = color;
        }

        private static void AppendVertices(Chunk chunk, Vector3 left, Vector3 right, Color32 color)
        {
            chunk.Vertices.Add(left);
            chunk.Vertices.Add(right);
            chunk.Colors.Add(color);
            chunk.Colors.Add(color);
            chunk.Uvs.Add(new Vector2(0f, 0f));
            chunk.Uvs.Add(new Vector2(1f, 0f));
            chunk.Points++;
        }

        private static void Upload(Chunk chunk)
        {
            var mesh = chunk.Mesh;
            mesh.SetVertices(chunk.Vertices);
            mesh.SetColors(chunk.Colors);
            mesh.SetUVs(0, chunk.Uvs);
            mesh.SetTriangles(chunk.Indices, 0, true);
        }

        private Chunk NextChunk()
        {
            int tier = Mathf.Clamp(GraphicsQuality.Current, 0, maxLength.Length - 1);
            int maxChunks = Mathf.Max(2, Mathf.CeilToInt(maxLength[tier] / (spacing * PointsPerChunk)));
            // Longueur maximale atteinte (ou qualité baissée) : les morceaux les plus anciens sont réutilisés.
            while (_chunks.Count >= maxChunks)
            {
                var oldest = _chunks[0];
                _chunks.RemoveAt(0);
                Recycle(oldest);
            }
            var chunk = _free.Count > 0 ? _free.Dequeue() : CreateChunk();
            chunk.Go.SetActive(true);
            _chunks.Add(chunk);
            return chunk;
        }

        private Chunk CreateChunk()
        {
            var go = new GameObject("Trace", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(_root, false);
            var mesh = new Mesh { name = "BoardTrail" };
            mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return new Chunk { Go = go, Mesh = mesh };
        }

        private static void Reset(Chunk chunk)
        {
            chunk.Vertices.Clear();
            chunk.Colors.Clear();
            chunk.Uvs.Clear();
            chunk.Indices.Clear();
            chunk.Points = 0;
            chunk.Mesh.Clear();
        }

        private void Recycle(Chunk chunk)
        {
            Reset(chunk);
            chunk.Go.SetActive(false);
            _free.Enqueue(chunk);
        }
    }
}
