using System.Collections.Generic;
using SnowRush.Core;
using SnowRush.Game;
using SnowRush.Player;
using SnowRush.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.Level
{
    /// <summary>
    /// Piste du mode Sans fin dans la scène, construite autour du rider à partir de <see cref="EndlessCourse"/> :
    /// <list type="bullet">
    /// <item>segments de 50 m (maillage + collider) de <see cref="behindDistance"/> derrière à <see cref="aheadDistance"/>
    /// devant ; un segment dépassé est recyclé pour le suivant (mêmes objets, maillage recalculé) ;</item>
    /// <item>sapins, rochers, tremplins, mâts et balises pris dans des réserves (pooling) puis rendus quand leur segment est recyclé ;
    /// pièces ajoutées et retirées par segment dans un <see cref="CoinField"/> ;</item>
    /// <item>relief lointain (vallée, collines, montagnes) en tronçons de 600 m à grandes mailles, sans collider ;</item>
    /// <item>le travail est étalé : quelques segments au plus par image, sauf autour du rider (jamais de trou sous lui).</item>
    /// </list>
    /// Le jeu (<see cref="DescentGame"/>) active la piste en mode Sans fin, et pour la Descente des cartes générées
    /// (FORÊT, NUIT) : il choisit le profil de la carte (<see cref="SetCourse"/>) et donne la position du rider. Un
    /// parcours avec arrivée a son arche, et plus aucun obstacle ni pièce au-delà.
    /// Repère : la position de cet objet est l'origine du parcours (sa rotation et son échelle sont ignorées).
    /// </summary>
    [DefaultExecutionOrder(-45)]
    public sealed class EndlessTrack : MonoBehaviour
    {
        /// <summary>Distance du point de départ depuis l'origine du parcours (m).</summary>
        public const float StartZ = EndlessCourse.RiderStartZ;

        [Header("Parcours")]
        [Tooltip("Graine de la piste : la même graine donne toujours la même piste.")]
        [SerializeField] private int seed = 20261208;
        [Tooltip("Piste détaillée construite devant le rider (m).")]
        [SerializeField] private float aheadDistance = 1200f;
        [Tooltip("Piste gardée derrière le rider (m) : la réapparition après une chute se fait un peu en arrière.")]
        [SerializeField] private float behindDistance = 100f;
        [Tooltip("Relief lointain construit devant le rider (m).")]
        [SerializeField] private float backdropAhead = 3600f;
        [SerializeField] private float backdropBehind = 600f;
        [Tooltip("Segments construits au plus par image (hors segments proches du rider, toujours construits tout de suite).")]
        [Range(1, 8)] [SerializeField] private int segmentsPerFrame = 1;

        [Header("Apparence")]
        [SerializeField] private Material snowMaterial;
        [Tooltip("Scintillement de la neige (facultatif, selon la qualité graphique).")]
        [SerializeField] private Material sparkleOverlay;
        [Tooltip("Relief lointain (neige). Vide : matériau de la piste.")]
        [SerializeField] private Material backdropMaterial;
        [SerializeField] private Material kickerMaterial;
        [SerializeField] private Mesh[] treeMeshes;
        [Tooltip("Matériaux des sapins (tronc, aiguilles), communs à tous les modèles.")]
        [SerializeField] private Material[] treeMaterials;
        [SerializeField] private Mesh[] rockMeshes;
        [Tooltip("Un matériau par modèle de rocher (le dernier sert pour les suivants).")]
        [SerializeField] private Material[] rockMaterials;
        [Tooltip("Mât d'éclairage modèle (inactif, avec FloodlightMast) : copié par paires le long de la piste. Vide : pas de mâts.")]
        [SerializeField] private GameObject floodlightTemplate;
        [Tooltip("Balises orange et noires du bord de piste (texture rayée dans la hauteur, comme sur la piste des Alpes), " +
                 "tous les 25 m de chaque côté. Vide : pas de balises.")]
        [SerializeField] private Material markerMaterial;
        [Tooltip("Arche d'arrivée des Descentes générées : mâts et banderole à damier.")]
        [SerializeField] private Material finishPoleMaterial;
        [SerializeField] private Material finishBannerMaterial;

        [Header("Performances")]
        [Tooltip("Les sapins plus petits que cette fraction de la hauteur de l'écran ne sont pas dessinés (0 = toujours). " +
                 "0,01 : un sapin de 8 m disparaît vers 700 m, où le brouillard le cache déjà en partie.")]
        [Range(0f, 0.05f)] [SerializeField] private float treeCullScreenHeight = 0.01f;
        [Tooltip("Idem pour les rochers.")]
        [Range(0f, 0.05f)] [SerializeField] private float rockCullScreenHeight = 0.006f;
        [Tooltip("Idem pour les mâts d'éclairage (leurs halos, la nuit, restent visibles de loin).")]
        [Range(0f, 0.05f)] [SerializeField] private float mastCullScreenHeight = 0.015f;
        [Tooltip("Idem pour les balises (poteaux de 2,1 m : 0,01 les cache vers 180 m).")]
        [Range(0f, 0.05f)] [SerializeField] private float markerCullScreenHeight = 0.01f;

        [Header("Pièces")]
        [SerializeField] private CoinField coins;
        [Tooltip("Vitesse de décollage utilisée pour poser les pièces en l'air au-dessus des tremplins (m/s), au départ puis au maximum de difficulté.")]
        [SerializeField] private Vector2 kickerCoinSpeed = new Vector2(17f, 23f);

        private EndlessCourse _course;
        private CourseGround _ground;
        private bool _syncPending;
        private float _focusZ = StartZ;
        private bool _initialized;
        private bool _visible = true;
        private bool _pristine;
        private Transform _segmentRoot, _backdropRoot, _treeRoot, _rockRoot, _kickerRoot, _lightRoot, _markerRoot, _finishRoot;

        private readonly Dictionary<int, Section> _segments = new Dictionary<int, Section>();
        private readonly Stack<Section> _freeSegments = new Stack<Section>();
        private readonly Dictionary<int, Section> _chunks = new Dictionary<int, Section>();
        private readonly Stack<Section> _freeChunks = new Stack<Section>();
        private readonly List<int> _scratchKeys = new List<int>();
        private readonly EndlessSegment _content = new EndlessSegment();

        private Pool[] _treePools, _rockPools;
        private Pool _kickerPool, _lightPool, _markerPool;
        private Mesh _markerMesh;

        private Grid _segmentGrid, _chunkGrid;

        /// <summary>Le parcours (fonction de hauteur, difficulté, contenu des segments).</summary>
        public EndlessCourse Course => _course ??= new EndlessCourse(seed);

        /// <summary>Graine du parcours par défaut (carte ALPES).</summary>
        public int DefaultSeed => seed;

        /// <summary>Pièces du départ à l'arrivée (parcours avec arrivée) ; 0 sans arrivée.</summary>
        public int CoinsOnCourse { get; private set; }

        /// <summary>Vrai : la piste se construit autour de <see cref="FocusZ"/> (mode Sans fin actif).</summary>
        public bool Streaming { get; set; }

        /// <summary>Position du rider le long du parcours (m depuis l'origine).</summary>
        public float FocusZ
        {
            get => _focusZ;
            set
            {
                _focusZ = value;
                if (value > StartZ + 1f) _pristine = false;
            }
        }

        /// <summary>Pièces de la piste (ajoutées et retirées avec les segments).</summary>
        public CoinField Coins => coins;

        /// <summary>Nombre de segments détaillés actuellement construits.</summary>
        public int SegmentCount => _segments.Count;

        /// <summary>Point de départ (monde) : sur l'axe, posé sur la neige par un raycast (<see cref="GroundPoint"/>).</summary>
        public Vector3 StartPosition => GroundPoint(Course.CenterX(StartZ), StartZ) + Vector3.up * 0.1f;

        /// <summary>
        /// Neige de la piste calculée par sa fonction de hauteur, dans le monde : sol de secours du rider (il ne peut pas
        /// passer à travers la piste, même si un collider de segment manque) et de la caméra.
        /// </summary>
        public CourseGround Ground
        {
            get
            {
                _ground ??= new CourseGround(Course, transform.position.ToNumerics());
                _ground.Course = Course;
                _ground.Origin = transform.position.ToNumerics();
                return _ground;
            }
        }

        public float StartHeading => Course.Heading(StartZ);

        /// <summary>Montre ou cache toute la piste (cachée hors du mode Sans fin : rien à dessiner ni à tester).</summary>
        public bool Visible
        {
            get => _visible;
            set
            {
                _visible = value;
                Initialize();
                _segmentRoot.gameObject.SetActive(value);
                _backdropRoot.gameObject.SetActive(value);
                _treeRoot.gameObject.SetActive(value);
                _rockRoot.gameObject.SetActive(value);
                _kickerRoot.gameObject.SetActive(value);
                _lightRoot.gameObject.SetActive(value);
                _finishRoot.gameObject.SetActive(value);
                if (coins != null) coins.gameObject.SetActive(value);
                if (value) _syncPending = true; // colliders des segments recréés à l'activation
            }
        }

        // ------------------------------------------------------------------ Repères

        public float LocalX(Vector3 world) => world.x - transform.position.x;
        public float LocalZ(Vector3 world) => world.z - transform.position.z;

        /// <summary>Point du terrain en coordonnées monde (calculé, sans raycast).</summary>
        public Vector3 SurfacePoint(float localX, float localZ)
            => transform.position + new Vector3(localX, Course.Height(localX, localZ), localZ);

        /// <summary>
        /// Point de la neige (monde) à la verticale d'un point du parcours : raycast vers le bas sur le collider du segment ;
        /// s'il ne trouve pas la neige à moins de 30 cm de la neige calculée, c'est la neige calculée.
        /// </summary>
        public Vector3 GroundPoint(float localX, float localZ)
        {
            Vector3 snow = SurfacePoint(localX, localZ);
            SyncColliders();
            int index = EndlessCourse.SegmentIndex(localZ, Course.SegmentLength);
            if (_segments.TryGetValue(index, out var section) && section.Collider != null && section.Collider.sharedMesh != null
                && section.Collider.Raycast(new Ray(snow + Vector3.up * 20f, Vector3.down), out var hit, 40f)
                && Mathf.Abs(hit.point.y - snow.y) < 0.3f)
                return hit.point;
            return snow;
        }

        /// <summary>
        /// État du segment sous un point du monde, pour la Console (quand le raycast du rider ne trouve pas la neige).
        /// </summary>
        public string DescribeGround(Vector3 world)
        {
            float z = LocalZ(world);
            int index = EndlessCourse.SegmentIndex(z, Course.SegmentLength);
            if (!_segments.TryGetValue(index, out var s))
                return $"Segment {index} : pas construit ({_segments.Count} segments construits, rider à z = {FocusZ:0}).";
            var col = s.Collider;
            Vector3 expected = transform.position + new Vector3(0f, Course.BaseHeight(index * Course.SegmentLength), index * Course.SegmentLength);
            string state = $"Segment {index} : objet {(s.Go.activeInHierarchy ? "actif" : "INACTIF")}, placé à " +
                           $"{s.Go.transform.position} (attendu {expected})";
            if (col == null) return state + ", sans collider.";
            var mesh = col.sharedMesh;
            state += $", collider {(col.enabled ? "activé" : "DÉSACTIVÉ")}, maillage du collider " +
                     $"{(mesh == null ? "AUCUN" : mesh.vertexCount + " sommets")}, bornes du collider " +
                     $"y {col.bounds.min.y:0.0}..{col.bounds.max.y:0.0}, z {col.bounds.min.z:0.0}..{col.bounds.max.z:0.0}";
            var ray = new Ray(new Vector3(world.x, world.y + 20f, world.z), Vector3.down);
            state += col.Raycast(ray, out var hit, 60f)
                ? $" ; Collider.Raycast le touche à y = {hit.point.y:0.00}."
                : " ; Collider.Raycast ne le touche pas.";
            return state;
        }

        // ------------------------------------------------------------------ Cycle de vie

        private void Awake() => Initialize();

        private void Update()
        {
            if (!Streaming || !_visible) return;
            Stream(segmentsPerFrame, 1, 2);
            SyncColliders();
        }

        /// <summary>
        /// Après la construction de segments : la physique prend en compte tout de suite leur position et leur collider
        /// (sinon un raycast pourrait ne pas les voir avant le prochain pas de physique).
        /// </summary>
        private void SyncColliders()
        {
            if (!_syncPending) return;
            _syncPending = false;
            Physics.SyncTransforms();
        }

        private void OnDestroy()
        {
            foreach (var s in _segments.Values) DestroyMesh(s.Mesh);
            foreach (var s in _freeSegments) DestroyMesh(s.Mesh);
            foreach (var s in _chunks.Values) DestroyMesh(s.Mesh);
            foreach (var s in _freeChunks) DestroyMesh(s.Mesh);
            DestroyMesh(_markerMesh);
            DestroyLevelMarkers();
        }

        /// <summary>
        /// Nouvelle partie : la piste repart du départ. Les segments du départ sont construits tout de suite (le rider y
        /// est posé), les autres pendant les images suivantes. Les pièces ramassées réapparaissent.
        /// </summary>
        public void ResetRun()
        {
            Initialize();
            FocusZ = StartZ;
            if (_pristine && _segments.Count > 0) return; // le rider n'a pas bougé depuis la dernière remise à zéro
            var keys = new List<int>(_segments.Keys);
            foreach (int k in keys) ReleaseSegment(k);
            if (coins != null) coins.ReleaseAll();
            Stream(0, 1, 2);
            SyncColliders();
            _pristine = true;
        }

        /// <summary>
        /// Change de parcours (carte, Descente avec arrivée ou Sans fin) : tout ce qui était construit est rendu aux
        /// réserves ; la nouvelle piste se construit autour du départ au prochain <see cref="ResetRun"/>.
        /// </summary>
        public void SetCourse(int courseSeed, EndlessCourseConfig config)
        {
            Initialize();
            var keys = new List<int>(_segments.Keys);
            foreach (int k in keys) ReleaseSegment(k);
            keys.Clear();
            keys.AddRange(_chunks.Keys);
            foreach (int k in keys) ReleaseChunk(k);
            if (coins != null) coins.ReleaseAll();
            _course = new EndlessCourse(courseSeed, config);
            if (_ground != null) _ground.Course = _course;
            BuildGrids();
            BuildFinish();
            CoinsOnCourse = _course.CountCoins(CoinField.CoinsPerKicker);
            _pristine = false;
            FocusZ = StartZ;
        }

        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            _segmentRoot = Child("Segments");
            _backdropRoot = Child("Relief lointain");
            _treeRoot = Child("Sapins");
            _rockRoot = Child("Rochers");
            _kickerRoot = Child("Tremplins");
            _lightRoot = Child("Projecteurs");
            _markerRoot = Child("Balises");
            _finishRoot = Child("Arrivée");
            BuildGrids();
            BuildFinish();

            int trees = treeMeshes != null ? treeMeshes.Length : 0;
            _treePools = new Pool[trees];
            for (int i = 0; i < trees; i++)
            {
                int variant = i;
                _treePools[i] = new Pool(() => CreateTree(variant));
            }
            int rocks = rockMeshes != null ? rockMeshes.Length : 0;
            _rockPools = new Pool[rocks];
            for (int i = 0; i < rocks; i++)
            {
                int variant = i;
                _rockPools[i] = new Pool(() => CreateRock(variant));
            }
            _kickerPool = new Pool(CreateKicker);
            _lightPool = new Pool(CreateFloodlight);
            _markerPool = new Pool(CreateMarker);
            if (snowMaterial == null) Debug.LogWarning("[SnowRush] EndlessTrack : matériau de neige manquant.", this);
        }

        /// <summary>Grilles des segments et du relief (les colonnes dépendent de la largeur de la piste du parcours).</summary>
        private void BuildGrids()
        {
            var c = Course.Config;
            int rows = Mathf.RoundToInt(c.SegmentLength / c.RowSpacing) + 1;
            _segmentGrid = new Grid(Course.MeshColumns(), rows, c.RowSpacing, false);
            int chunkRows = Mathf.RoundToInt(c.BackdropChunkLength / c.BackdropRowSpacing) + 1;
            _chunkGrid = new Grid(Course.BackdropColumns(), chunkRows, c.BackdropRowSpacing, true);
        }

        /// <summary>
        /// Arche d'arrivée (parcours avec arrivée) : deux mâts rouges de part et d'autre de la zone praticable et une
        /// banderole à damier, comme sur la Descente des Alpes. Sans collider : elle est au-dessus de la piste.
        /// </summary>
        private void BuildFinish()
        {
            for (int i = _finishRoot.childCount - 1; i >= 0; i--)
            {
                var child = _finishRoot.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            if (!Course.HasFinish) return;
            var c = Course.Config;
            float z = c.FinishZ, half = c.RideHalfWidth + 3f;
            const float poleHeight = 9f;
            // En travers de la piste (perpendiculaire à son cap) : l'arche reste droite face au rider dans un virage.
            float heading = Course.Heading(z), cos = Mathf.Cos(heading), sin = Mathf.Sin(heading);
            float centerX = Course.CenterX(z);
            Vector3 left = SurfacePoint(centerX - half * cos, z + half * sin);
            Vector3 right = SurfacePoint(centerX + half * cos, z - half * sin);
            foreach (var ground in new[] { left, right })
            {
                var pole = Primitive(PrimitiveType.Cylinder, "Mât d'arrivée", finishPoleMaterial);
                pole.transform.position = ground + Vector3.up * (poleHeight * 0.5f - 0.5f);
                pole.transform.localScale = new Vector3(0.45f, poleHeight * 0.5f, 0.45f);
            }
            var banner = Primitive(PrimitiveType.Cube, "Banderole d'arrivée", finishBannerMaterial);
            Vector3 across = right - left;
            banner.transform.SetPositionAndRotation(
                (left + right) * 0.5f + Vector3.up * (poleHeight - 1.7f + Mathf.Abs(across.y) * 0.5f),
                Quaternion.LookRotation(Vector3.Cross(new Vector3(across.x, 0f, across.z).normalized, Vector3.up), Vector3.up));
            banner.transform.localScale = new Vector3(new Vector2(across.x, across.z).magnitude, 2.2f, 0.25f);
        }

        private GameObject Primitive(PrimitiveType type, string name, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            }
            go.transform.SetParent(_finishRoot, true);
            var r = go.GetComponent<Renderer>();
            if (material != null) r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        private Transform Child(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }

        // ------------------------------------------------------------------ Construction autour du rider

        private void Stream(int segmentBudget, int chunkBudget, int urgentAhead)
        {
            var c = Course.Config;
            float length = c.SegmentLength;
            int focus = EndlessCourse.SegmentIndex(FocusZ, length);
            int min = EndlessCourse.SegmentIndex(FocusZ - behindDistance, length);
            int max = EndlessCourse.SegmentIndex(FocusZ + aheadDistance, length);

            _scratchKeys.Clear();
            foreach (var pair in _segments)
                if (pair.Key < min || pair.Key > max) _scratchKeys.Add(pair.Key);
            foreach (int k in _scratchKeys) ReleaseSegment(k);

            // Autour du rider : toujours, tout de suite. Ensuite devant, puis derrière, dans la limite du budget.
            for (int k = Mathf.Max(min, focus - 1); k <= Mathf.Min(max, focus + urgentAhead); k++)
                if (!_segments.ContainsKey(k)) BuildSegment(k);
            int built = 0;
            for (int k = focus + urgentAhead + 1; k <= max && built < segmentBudget; k++)
            {
                if (_segments.ContainsKey(k)) continue;
                BuildSegment(k);
                built++;
            }
            for (int k = focus - 2; k >= min && built < segmentBudget; k--)
            {
                if (_segments.ContainsKey(k)) continue;
                BuildSegment(k);
                built++;
            }

            float chunkLength = c.BackdropChunkLength;
            int chunkFocus = Mathf.FloorToInt(FocusZ / chunkLength);
            int chunkMin = Mathf.FloorToInt((FocusZ - backdropBehind) / chunkLength);
            int chunkMax = Mathf.FloorToInt((FocusZ + backdropAhead) / chunkLength);
            _scratchKeys.Clear();
            foreach (var pair in _chunks)
                if (pair.Key < chunkMin || pair.Key > chunkMax) _scratchKeys.Add(pair.Key);
            foreach (int k in _scratchKeys) ReleaseChunk(k);
            int chunks = 0;
            for (int k = chunkFocus; k <= chunkMax && chunks < chunkBudget; k++)
            {
                if (_chunks.ContainsKey(k)) continue;
                BuildChunk(k);
                chunks++;
            }
            for (int k = chunkFocus - 1; k >= chunkMin && chunks < chunkBudget; k--)
            {
                if (_chunks.ContainsKey(k)) continue;
                BuildChunk(k);
                chunks++;
            }
        }

        private void BuildSegment(int index)
        {
            var c = Course.Config;
            var section = _freeSegments.Count > 0 ? _freeSegments.Pop() : CreateSection("Segment", true);
            section.Index = index;
            float z0 = index * c.SegmentLength;
            _segmentGrid.Fill(Course, section, z0, transform.position);
            section.Go.name = "Segment " + index;
            section.Go.SetActive(true);
            AttachCollider(section);
            _segments[index] = section;

            Course.Generate(index, _content);
            foreach (var o in _content.Obstacles)
            {
                if (o.Kind == EndlessObstacleKind.Tree) PlaceTree(section, o);
                else PlaceRock(section, o);
            }
            if (_content.HasKicker) PlaceKicker(section, _content.Kicker, index);
            if (floodlightTemplate != null)
                foreach (var light in _content.Lights) PlaceFloodlight(section, light);
            if (markerMaterial != null)
                foreach (var marker in _content.Markers) PlaceMarker(section, marker);
            if (coins != null)
            {
                float height = coins.CoinHeight;
                foreach (var coin in _content.Coins)
                    coins.Spawn(SurfacePoint(coin.X, coin.Z) + Vector3.up * height, index);
            }
        }

        private void ReleaseSegment(int index)
        {
            if (!_segments.TryGetValue(index, out var section)) return;
            _segments.Remove(index);
            foreach (var item in section.Items) item.Pool.Release(item.Go);
            section.Items.Clear();
            if (coins != null) coins.ReleaseGroup(index);
            // Collider vidé avant de rendre le segment : recyclé, il ne garde jamais son ancienne forme, même un instant.
            if (section.Collider != null) section.Collider.sharedMesh = null;
            section.Go.SetActive(false);
            _freeSegments.Push(section);
        }

        /// <summary>
        /// Donne au collider du segment son maillage une fois l'objet actif et placé. Assigner le maillage d'un collider
        /// dont l'objet est inactif, puis l'activer, est la façon de faire suspectée de la chute au départ (raycasts du rider
        /// qui ne trouvaient plus la neige) : ce n'est plus jamais fait. La physique est synchronisée avant les raycasts
        /// suivants (<see cref="SyncColliders"/>).
        /// </summary>
        private void AttachCollider(Section section)
        {
            if (section.Collider == null) return;
            section.Collider.sharedMesh = null;
            section.Collider.sharedMesh = section.Mesh;
            _syncPending = true;
        }

        private void BuildChunk(int index)
        {
            var section = _freeChunks.Count > 0 ? _freeChunks.Pop() : CreateSection("Relief", false);
            section.Index = index;
            _chunkGrid.Fill(Course, section, index * Course.Config.BackdropChunkLength, transform.position);
            section.Go.name = "Relief " + index;
            section.Go.SetActive(true);
            _chunks[index] = section;
        }

        private void ReleaseChunk(int index)
        {
            if (!_chunks.TryGetValue(index, out var section)) return;
            _chunks.Remove(index);
            section.Go.SetActive(false);
            _freeChunks.Push(section);
        }

        private Section CreateSection(string name, bool track)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(track ? _segmentRoot : _backdropRoot, false);
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            var mesh = new Mesh { name = track ? "Endless segment" : "Endless relief", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
            var section = new Section { Go = go, Mesh = mesh };
            if (track)
            {
                renderer.sharedMaterial = snowMaterial;
                section.Collider = go.AddComponent<MeshCollider>();
                section.Collider.sharedMesh = null; // maillage donné une fois le segment actif et rempli (AttachCollider)
                go.AddComponent<SnowSurface>();
                if (sparkleOverlay != null) go.AddComponent<SnowSparkle>().Overlay = sparkleOverlay;
            }
            else
            {
                renderer.sharedMaterial = backdropMaterial != null ? backdropMaterial : snowMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            return section;
        }

        // ------------------------------------------------------------------ Obstacles et tremplins

        private void PlaceTree(Section section, in EndlessObstacle o)
        {
            if (_treePools.Length == 0) return;
            var pool = _treePools[o.Variant % _treePools.Length];
            var go = pool.Acquire();
            float width = o.Size * Mathf.Lerp(0.85f, 1.1f, o.ShapeA);
            var t = go.transform;
            t.SetPositionAndRotation(SurfacePoint(o.X, o.Z) - Vector3.up * 0.3f, Quaternion.Euler(0f, o.Yaw, 0f));
            t.localScale = new Vector3(width, o.Size, width);
            go.SetActive(true);
            section.Items.Add(new Item { Pool = pool, Go = go });
        }

        private void PlaceRock(Section section, in EndlessObstacle o)
        {
            if (_rockPools.Length == 0) return;
            int variant = o.Variant % _rockPools.Length;
            var pool = _rockPools[variant];
            var go = pool.Acquire();
            // Comme les rochers de la Descente : taille = plus grande dimension horizontale, base enfouie de 30 %.
            var b = rockMeshes[variant].bounds;
            float s = o.Size / Mathf.Max(b.size.x, b.size.z, 0.01f);
            float squash = Mathf.Lerp(0.75f, 1.05f, o.ShapeA);
            var t = go.transform;
            t.localScale = new Vector3(s, s * squash, s);
            float bottom = b.min.y * s * squash, height = b.size.y * s * squash;
            t.SetPositionAndRotation(SurfacePoint(o.X, o.Z) - Vector3.up * (bottom + height * 0.3f),
                                     Quaternion.Euler(o.ShapeB * 10f - 5f, o.Yaw, o.ShapeC * 10f - 5f));
            go.SetActive(true);
            section.Items.Add(new Item { Pool = pool, Go = go });
        }

        private void PlaceKicker(Section section, in EndlessKicker k, int index)
        {
            var go = _kickerPool.Acquire();
            var ramp = go.GetComponent<KickerRamp>();
            ramp.width = k.Width;
            ramp.length = k.Length;
            ramp.height = k.Height;
            Vector3 n = Course.Normal(k.X, k.Z).ToUnity();
            Vector3 dir = new Vector3(Mathf.Sin(k.Heading), 0f, Mathf.Cos(k.Heading));
            go.transform.SetPositionAndRotation(SurfacePoint(k.X, k.Z), Quaternion.LookRotation(Vector3.ProjectOnPlane(dir, n), n));
            go.SetActive(true); // OnEnable : le tremplin construit son maillage à la nouvelle taille
            section.Items.Add(new Item { Pool = _kickerPool, Go = go });
            if (coins != null)
            {
                float speed = Mathf.Lerp(kickerCoinSpeed.x, kickerCoinSpeed.y, Course.Difficulty(k.Z));
                coins.SpawnKickerCoins(ramp, index, speed);
            }
        }

        /// <summary>Mât d'éclairage au bord de la piste, tourné vers l'axe (son +X vise la piste).</summary>
        private void PlaceFloodlight(Section section, in EndlessLight l)
        {
            var go = _lightPool.Acquire();
            float yaw = Course.Heading(l.Z) * Mathf.Rad2Deg + (l.Side < 0 ? 0f : 180f);
            go.transform.SetPositionAndRotation(SurfacePoint(l.X, l.Z) - Vector3.up * 0.15f, Quaternion.Euler(0f, yaw, 0f));
            // Flaque réglée par le profil de la carte (piste plus ou moins large, mâts plus ou moins serrés).
            var c = Course.Config;
            var mast = go.GetComponent<FloodlightMast>();
            if (mast != null) mast.Configure(new Vector3(c.LightReach, c.LightHeight, 0f), c.LightRange);
            go.SetActive(true);
            section.Items.Add(new Item { Pool = _lightPool, Go = go });
        }

        /// <summary>Balise du bord de piste, plantée droite dans la neige ; sans collider : la frôler ne fait pas chuter.</summary>
        private void PlaceMarker(Section section, in EndlessMarker m)
        {
            var go = _markerPool.Acquire();
            go.transform.SetPositionAndRotation(SurfacePoint(m.X, m.Z) - Vector3.up * 0.3f, Quaternion.identity);
            go.GetComponent<MeshRenderer>().sharedMaterial = MarkerMaterialFor(m.Side);
            go.SetActive(true);
            section.Items.Add(new Item { Pool = _markerPool, Go = go });
        }

        // ------------------------------------------------------------------ Balises aux couleurs du niveau

        private Material _levelMarkerLeft, _levelMarkerRight;
        private Texture2D _levelMarkerLeftTex, _levelMarkerRightTex;
        private PisteLevel _markerLevel;

        /// <summary>
        /// Matériau d'une balise : celui de la scène (bandes orange et noires) sans niveau de piste ; sinon une copie aux
        /// couleurs du niveau, sommet orange pour les balises de droite (dans le sens de la descente), comme les jalons
        /// des stations.
        /// </summary>
        private Material MarkerMaterialFor(int side)
        {
            var level = _course != null ? _course.Config.Level : PisteLevel.None;
            if (level == PisteLevel.None || markerMaterial == null) return markerMaterial;
            if (_levelMarkerLeft == null || _markerLevel != level) BuildLevelMarkers(level);
            return side > 0 ? _levelMarkerRight : _levelMarkerLeft;
        }

        private void BuildLevelMarkers(PisteLevel level)
        {
            DestroyLevelMarkers();
            _markerLevel = level;
            var c = PisteLevels.Color(level);
            var color = new Color(c.X, c.Y, c.Z);
            _levelMarkerLeftTex = LevelMarkerTexture(color, false);
            _levelMarkerRightTex = LevelMarkerTexture(color, true);
            _levelMarkerLeft = LevelMarkerMaterial(level, _levelMarkerLeftTex, "gauche");
            _levelMarkerRight = LevelMarkerMaterial(level, _levelMarkerRightTex, "droite");
        }

        private Material LevelMarkerMaterial(PisteLevel level, Texture2D texture, string side) =>
            new Material(markerMaterial)
            {
                name = $"Balise {PisteLevels.Name(level)} ({side})",
                mainTexture = texture,
                hideFlags = HideFlags.DontSave,
            };

        /// <summary>
        /// Texture d'une balise (V le long de la hauteur, 0 au pied) : couleur du niveau avec deux bandes blanches, sommet
        /// orange vif pour celles de droite. Quelques octets : 4 × 64 pixels, sans mipmaps.
        /// </summary>
        private static Texture2D LevelMarkerTexture(Color level, bool right)
        {
            const int w = 4, h = 64;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = right ? "Balise (droite)" : "Balise (gauche)",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color32[w * h];
            Color32 body = level, white = new Color32(245, 247, 250, 255), orange = new Color32(255, 112, 12, 255);
            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                Color32 col = body;
                if (right && v > 0.78f) col = orange;
                else if ((v > 0.40f && v < 0.46f) || (v > 0.60f && v < 0.66f)) col = white;
                for (int x = 0; x < w; x++) pixels[y * w + x] = col;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void DestroyLevelMarkers()
        {
            DestroyRuntimeObject(_levelMarkerLeft);
            DestroyRuntimeObject(_levelMarkerRight);
            DestroyRuntimeObject(_levelMarkerLeftTex);
            DestroyRuntimeObject(_levelMarkerRightTex);
            _levelMarkerLeft = _levelMarkerRight = null;
            _levelMarkerLeftTex = _levelMarkerRightTex = null;
        }

        private static void DestroyRuntimeObject(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        private GameObject CreateTree(int variant)
        {
            var go = new GameObject("Sapin");
            go.SetActive(false);
            go.transform.SetParent(_treeRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = treeMeshes[variant];
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = treeMaterials;
            AddDistanceCulling(go, renderer, treeMeshes[variant], treeCullScreenHeight);
            // Collider : tronc + base du feuillage (comme les sapins de la Descente).
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.25f, 0f);
            col.height = 0.5f;
            col.radius = 0.07f;
            go.AddComponent<Obstacle>().blocksCamera = false;
            return go;
        }

        private GameObject CreateRock(int variant)
        {
            var go = new GameObject("Rocher");
            go.SetActive(false);
            go.transform.SetParent(_rockRoot, false);
            var mesh = rockMeshes[variant];
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var materials = rockMaterials;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial =
                materials != null && materials.Length > 0 ? materials[Mathf.Min(variant, materials.Length - 1)] : snowMaterial;
            AddDistanceCulling(go, renderer, mesh, rockCullScreenHeight);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<Obstacle>();
            return go;
        }

        private GameObject CreateKicker()
        {
            var go = new GameObject("Tremplin");
            go.SetActive(false); // le tremplin ne construit son maillage qu'une fois sa taille réglée
            go.transform.SetParent(_kickerRoot, false);
            go.AddComponent<KickerRamp>();
            go.AddComponent<SnowSurface>();
            go.GetComponent<MeshRenderer>().sharedMaterial = kickerMaterial != null ? kickerMaterial : snowMaterial;
            // Scintillement et flaques des projecteurs aussi sur les tremplins (sinon ils restent sombres la nuit).
            if (sparkleOverlay != null) go.AddComponent<SnowSparkle>().Overlay = sparkleOverlay;
            return go;
        }

        private GameObject CreateMarker()
        {
            var go = new GameObject("Balise");
            go.SetActive(false);
            go.transform.SetParent(_markerRoot, false);
            if (_markerMesh == null) _markerMesh = ProceduralMeshes.MarkerPole();
            go.AddComponent<MeshFilter>().sharedMesh = _markerMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = markerMaterial;
            AddDistanceCulling(go, renderer, _markerMesh, markerCullScreenHeight);
            return go;
        }

        private GameObject CreateFloodlight()
        {
            var go = Instantiate(floodlightTemplate, _lightRoot, false);
            go.name = "Projecteur";
            go.SetActive(false);
            var mesh = go.GetComponent<MeshFilter>();
            var renderer = go.GetComponent<MeshRenderer>();
            if (mesh != null && renderer != null && go.GetComponent<LODGroup>() == null)
                AddDistanceCulling(go, renderer, mesh.sharedMesh, mastCullScreenHeight);
            return go;
        }

        /// <summary>
        /// Les objets de la piste ne sont pas regroupés (ils bougent avec les segments) : ceux qui ne font plus que
        /// quelques pixels ne sont pas dessinés. Taille et centre donnés à partir du maillage (les bornes d'un objet
        /// inactif ne sont pas fiables).
        /// </summary>
        private static void AddDistanceCulling(GameObject go, Renderer renderer, Mesh mesh, float screenHeight)
        {
            if (screenHeight <= 0f || mesh == null) return;
            var lod = go.AddComponent<LODGroup>();
            var b = mesh.bounds;
            lod.localReferencePoint = b.center;
            lod.size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            lod.SetLODs(new[] { new LOD(screenHeight, new[] { renderer }) });
        }

        private static void DestroyMesh(Mesh mesh)
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }

        // ------------------------------------------------------------------ Types internes

        /// <summary>Segment de piste ou tronçon de relief : un objet, son maillage, ce qui y est posé.</summary>
        private sealed class Section
        {
            public int Index;
            public GameObject Go;
            public Mesh Mesh;
            public MeshCollider Collider;
            public readonly List<Item> Items = new List<Item>(32);
        }

        private struct Item
        {
            public Pool Pool;
            public GameObject Go;
        }

        /// <summary>Réserve d'objets inactifs réutilisés.</summary>
        private sealed class Pool
        {
            private readonly Stack<GameObject> _free = new Stack<GameObject>();
            private readonly System.Func<GameObject> _create;

            public Pool(System.Func<GameObject> create) => _create = create;

            public GameObject Acquire() => _free.Count > 0 ? _free.Pop() : _create();

            public void Release(GameObject go)
            {
                go.SetActive(false);
                _free.Push(go);
            }
        }

        /// <summary>
        /// Grille de sommets (colonnes = écarts à l'axe, rangées le long de la piste) remplie à partir de la fonction de
        /// hauteur. Normales et tangentes par différences sur une grille élargie d'une rangée et d'une colonne de chaque
        /// côté : elles ne dépendent que de la fonction, donc deux segments voisins ont les mêmes au raccord. Sur une piste
        /// dessinée, les colonnes sont des écarts mesurés en travers de la piste (× <see cref="EndlessCourse.Row.Scale"/>
        /// selon X) : la piste garde sa largeur dans les virages.
        /// </summary>
        private sealed class Grid
        {
            private readonly float[] _cols;
            private readonly int _rows;
            private readonly float _rowSpacing;
            private readonly bool _backdrop;
            private readonly int[] _triangles;
            private readonly float[] _heights;
            private readonly float[] _extCols;
            private readonly Vector3[] _vertices;
            private readonly Vector3[] _normals;
            private readonly Vector4[] _tangents;
            private readonly Vector2[] _uvs;

            public Grid(float[] columns, int rows, float rowSpacing, bool backdrop)
            {
                _cols = columns;
                _rows = rows;
                _rowSpacing = rowSpacing;
                _backdrop = backdrop;
                int nc = columns.Length;
                _extCols = new float[nc + 2];
                _extCols[0] = columns[0] - (columns[1] - columns[0]);
                for (int i = 0; i < nc; i++) _extCols[i + 1] = columns[i];
                _extCols[nc + 1] = columns[nc - 1] + (columns[nc - 1] - columns[nc - 2]);
                _heights = new float[(rows + 2) * (nc + 2)];
                int count = rows * nc;
                _vertices = new Vector3[count];
                _normals = new Vector3[count];
                _tangents = new Vector4[count];
                _uvs = new Vector2[count];
                _triangles = new int[(rows - 1) * (nc - 1) * 6];
                int t = 0;
                for (int r = 0; r < rows - 1; r++)
                {
                    for (int c = 0; c < nc - 1; c++)
                    {
                        int a = r * nc + c, b = a + 1, d = a + nc, e = d + 1;
                        _triangles[t++] = a; _triangles[t++] = d; _triangles[t++] = b;
                        _triangles[t++] = b; _triangles[t++] = d; _triangles[t++] = e;
                    }
                }
            }

            public void Fill(EndlessCourse course, Section section, float z0, Vector3 origin)
            {
                int nc = _cols.Length, ec = nc + 2;
                float baseY = course.BaseHeight(z0);
                // Les UV repartent à zéro tous les 600 m (un nombre entier de répétitions de la texture) : pas de perte de
                // précision au bout de plusieurs kilomètres.
                float uvZ0 = Mathf.Floor(z0 / 600f) * 600f;
                for (int r = -1; r <= _rows; r++)
                {
                    var row = course.RowAt(z0 + r * _rowSpacing);
                    int baseIndex = (r + 1) * ec;
                    for (int c = 0; c < ec; c++)
                    {
                        float x = row.Center + _extCols[c] * row.Scale;
                        _heights[baseIndex + c] = _backdrop ? course.BackdropHeight(row, x) : course.Height(row, x);
                    }
                }

                for (int r = 0; r < _rows; r++)
                {
                    float z = z0 + r * _rowSpacing;
                    var row = course.RowAt(z);
                    for (int c = 0; c < nc; c++)
                    {
                        int i = r * nc + c;
                        int h = (r + 1) * ec + (c + 1);
                        float x = row.Center + _cols[c] * row.Scale;
                        float height = _heights[h];
                        // Pente latérale (rangée : X varie seul) puis pente le long de la colonne (X suit l'axe et, sur
                        // une piste dessinée, l'écartement des colonnes).
                        float dhdx = (_heights[h + 1] - _heights[h - 1]) / ((_extCols[c + 2] - _extCols[c]) * row.Scale);
                        float dhdzColumn = (_heights[h + ec] - _heights[h - ec]) / (2f * _rowSpacing);
                        float dhdz = dhdzColumn - dhdx * (row.CenterSlope + _cols[c] * row.ScaleSlope);
                        var normal = new Vector3(-dhdx, 1f, -dhdz).normalized;
                        var tangent = new Vector3(1f, dhdx, 0f).normalized;
                        _vertices[i] = new Vector3(x, height - baseY, z - z0);
                        _normals[i] = normal;
                        _tangents[i] = new Vector4(tangent.x, tangent.y, tangent.z, -1f);
                        _uvs[i] = new Vector2(x / 6f, (z - uvZ0) / 6f);
                    }
                }

                var mesh = section.Mesh;
                bool fresh = mesh.vertexCount != _vertices.Length;
                if (fresh) mesh.Clear();
                mesh.SetVertices(_vertices);
                mesh.SetNormals(_normals);
                mesh.SetTangents(_tangents);
                mesh.SetUVs(0, _uvs);
                if (fresh) mesh.SetTriangles(_triangles, 0, false);
                mesh.RecalculateBounds();
                section.Go.transform.position = origin + new Vector3(0f, baseY, z0);
            }
        }
    }
}
