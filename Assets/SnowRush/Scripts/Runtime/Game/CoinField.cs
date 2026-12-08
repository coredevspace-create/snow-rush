using System;
using System.Collections.Generic;
using SnowRush.Level;
using SnowRush.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.Game
{
    /// <summary>
    /// Pièces à ramasser : lignes au sol entre les tremplins (droites, en S, en diagonale), pièces sur la rampe et
    /// en l'air dans l'axe de chaque tremplin. Placement reproductible (graine), jamais dans un obstacle.
    /// Ramassage sans physique : distance au trajet du rider entre deux images (aucune pièce « traversée » à grande
    /// vitesse), plus un aimant qui attire les pièces proches.
    ///
    /// Deux usages : avec une piste (champ « Slope »), les pièces de la Descente sont posées au démarrage ; sans
    /// piste (mode Sans fin), le jeu ajoute des pièces par groupes (<see cref="Spawn"/>, un groupe = un segment) et les
    /// retire quand le segment est recyclé (<see cref="ReleaseGroup"/>). Les objets des pièces sont réutilisés.
    /// </summary>
    public sealed class CoinField : MonoBehaviour
    {
        [SerializeField] private SlopeTerrain slope;
        [Tooltip("Parent des tremplins (KickerRamp).")]
        [SerializeField] private Transform kickers;
        [SerializeField] private PlayerController player;
        [Tooltip("Bord et emblème (or poli).")]
        [SerializeField] private Material coinMaterial;
        [Tooltip("Fond des faces (or plus sombre). Facultatif : le matériau principal est utilisé sinon.")]
        [SerializeField] private Material coinFaceMaterial;
        [SerializeField] private int seed = 2024;

        [Header("Placement")]
        [Tooltip("Distance entre deux lignes de pièces au sol (m).")]
        [SerializeField] private float lineSpacing = 55f;
        [SerializeField] private float firstLineDistance = 60f;
        [Tooltip("Aucune pièce au-delà (m) : la ligne d'arrivée est plus bas.")]
        [SerializeField] private float lastLineDistance = 1200f;
        [SerializeField] private int coinsPerLine = 7;
        [SerializeField] private float coinHeight = 0.85f;

        [Header("Ramassage")]
        [Tooltip("Distance au trajet du rider en dessous de laquelle la pièce est ramassée (m).")]
        [SerializeField] private float pickupRadius = 1.5f;
        [Tooltip("Les pièces plus proches que cette distance sont attirées vers le rider (m). 0 = pas d'aimant.")]
        [SerializeField] private float magnetRadius = 3.4f;
        [SerializeField] private float coinDiameter = 0.5f;
        [Tooltip("Les pièces plus petites que cette fraction de la hauteur de l'écran ne sont pas dessinées (0 = toujours). " +
                 "0,003 : une pièce disparaît au-delà de ~140 m (5 s d'avance à 100 km/h).")]
        [Range(0f, 0.02f)] [SerializeField] private float cullScreenHeight = 0.003f;
        [Tooltip("Au-delà de cette distance du rider (m), les pièces ne tournent plus et ne flottent plus : elles n'y font que " +
                 "quelques pixels. Autant de transforms en moins à mettre à jour à chaque image (mobile). 0 = toujours animées.")]
        [SerializeField] private float animateDistance = 90f;

        /// <summary>Pièces posées par tremplin : trois sur la rampe, quatre en l'air (<see cref="SpawnKickerCoins"/>).</summary>
        public const int CoinsPerKicker = 7;

        /// <summary>Une pièce vient d'être ramassée.</summary>
        public event Action Collected;
        public int Total => _coins.Count;
        public int Remaining { get; private set; }
        /// <summary>Hauteur des pièces au-dessus du sol (m).</summary>
        public float CoinHeight => coinHeight;

        private sealed class Coin
        {
            public Transform Root;
            public int Group;
            public Vector3 Home;
            public Vector3 Position;
            public float Phase;
            public bool Attracted;
            public float AttractTime;
            public float TakenTime = -1f;
            /// <summary>Ramassée et encore visible (petit envol avant de disparaître).</summary>
            public bool Popping;
        }

        private const float PopDuration = 0.25f;
        private readonly List<Coin> _coins = new List<Coin>();
        private readonly Stack<Coin> _pool = new Stack<Coin>();
        private readonly List<Vector3> _kickerCoins = new List<Vector3>(8);
        private readonly Collider[] _overlaps = new Collider[16];
        private Mesh _mesh;
        private Material[] _materials;
        private float _spin;
        private Vector3 _lastBody;
        private bool _hasLastBody;

        private bool _built;

        private void Start() => EnsureBuilt();

        /// <summary>
        /// Pose les pièces de la Descente si ce n'est pas déjà fait. Le jeu l'appelle avant de cacher le décor de la
        /// Descente (mode Sans fin choisi au lancement) : les obstacles doivent être actifs pour être évités.
        /// </summary>
        public void EnsureBuilt()
        {
            if (_built) return;
            _built = true;
            Build();
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        /// <summary>Remet toutes les pièces en place (nouvelle descente).</summary>
        public void ResetAll()
        {
            foreach (var coin in _coins)
            {
                coin.TakenTime = -1f;
                coin.Popping = false;
                coin.Attracted = false;
                coin.Position = coin.Home;
                coin.Root.position = coin.Home;
                coin.Root.localScale = Vector3.one;
                coin.Root.gameObject.SetActive(true);
            }
            Remaining = _coins.Count;
            _hasLastBody = false;
        }

        // ------------------------------------------------------------------ Pièces ajoutées par le jeu (mode Sans fin)

        /// <summary>Ajoute une pièce (réutilise une pièce rendue si possible).</summary>
        public void Spawn(Vector3 position, int group)
        {
            if (!EnsureAssets()) return;
            var coin = _pool.Count > 0 ? _pool.Pop() : CreateCoin();
            coin.Group = group;
            coin.Home = coin.Position = position;
            coin.TakenTime = -1f;
            coin.Popping = false;
            coin.Attracted = false;
            coin.Phase = (_coins.Count + group * 3) * 0.7f;
            coin.Root.position = position;
            coin.Root.localScale = Vector3.one;
            coin.Root.gameObject.SetActive(true);
            _coins.Add(coin);
            Remaining++;
        }

        /// <summary>Retire les pièces d'un groupe (segment recyclé) : elles retournent dans la réserve.</summary>
        public void ReleaseGroup(int group)
        {
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                var coin = _coins[i];
                if (coin.Group != group) continue;
                Recycle(coin);
                int last = _coins.Count - 1;
                _coins[i] = _coins[last];
                _coins.RemoveAt(last);
            }
        }

        /// <summary>Retire toutes les pièces (nouvelle partie Sans fin).</summary>
        public void ReleaseAll()
        {
            foreach (var coin in _coins) Recycle(coin);
            _coins.Clear();
            Remaining = 0;
            _hasLastBody = false;
        }

        /// <summary>Pièces d'un tremplin : trois sur la rampe, quatre dans l'axe du saut (vitesse de décollage donnée).</summary>
        public void SpawnKickerCoins(KickerRamp kicker, int group, float takeoffSpeed)
        {
            KickerCoinPositions(kicker, takeoffSpeed, _kickerCoins);
            foreach (var p in _kickerCoins) Spawn(p, group);
        }

        private void Recycle(Coin coin)
        {
            if (coin.TakenTime < 0f) Remaining--;
            coin.Attracted = false;
            coin.Popping = false;
            coin.Root.gameObject.SetActive(false);
            _pool.Push(coin);
        }

        // ------------------------------------------------------------------ Ramassage

        private void Update()
        {
            if (_coins.Count == 0) return;
            float now = Time.time;
            float dt = Time.deltaTime;
            _spin = (_spin + dt * 180f) % 360f;
            Quaternion spin = Quaternion.Euler(0f, _spin, 0f);

            bool canPick = player != null && player.enabled && !player.IsCrashed;
            Vector3 body = player != null ? player.transform.position + player.transform.up * coinHeight : Vector3.zero;
            Vector3 riderVelocity = player != null && player.Simulation != null ? player.Velocity : Vector3.zero;
            // Trajet du corps depuis l'image précédente : à 100 km/h, le rider parcourt près d'un mètre par image.
            Vector3 from = _hasLastBody && canPick ? _lastBody : body;
            _lastBody = body;
            _hasLastBody = canPick;
            float r2 = pickupRadius * pickupRadius;
            float m2 = magnetRadius * magnetRadius;
            // Sans rider (scène de test), toutes les pièces sont animées.
            float far2 = player != null && animateDistance > 0f ? animateDistance * animateDistance : float.PositiveInfinity;

            foreach (var coin in _coins)
            {
                if (coin.TakenTime < 0f)
                {
                    // Loin du rider : ni ramassage possible, ni animation visible. Une pièce attirée est toujours traitée
                    // (elle doit revenir à sa place si le rider tombe ou réapparaît plus loin).
                    if (!coin.Attracted && (coin.Position - body).sqrMagnitude > far2) continue;
                    if (canPick)
                    {
                        if (coin.Attracted)
                        {
                            // Aimant : la pièce suit le rider et le rejoint en accélérant.
                            float t = now - coin.AttractTime;
                            coin.Position += riderVelocity * dt;
                            coin.Position = Vector3.MoveTowards(coin.Position, body, (8f + 60f * t) * dt);
                        }
                        else if (magnetRadius > 0f && (coin.Position - body).sqrMagnitude < m2)
                        {
                            coin.Attracted = true;
                            coin.AttractTime = now;
                        }

                        if (SqrDistanceToSegment(coin.Position, from, body) < (coin.Attracted ? 0.36f : r2))
                        {
                            Take(coin, now);
                            continue;
                        }
                    }
                    else if (coin.Attracted)
                    {
                        coin.Attracted = false;
                        coin.Position = coin.Home;
                    }

                    float bob = coin.Attracted ? 0f : 0.06f * Mathf.Sin(now * 2.4f + coin.Phase);
                    coin.Root.position = coin.Position + Vector3.up * bob;
                    coin.Root.rotation = spin;
                }
                else if (coin.Popping)
                {
                    // Petit envol en tournant vite, puis disparition.
                    float t = (now - coin.TakenTime) / PopDuration;
                    if (t >= 1f)
                    {
                        coin.Popping = false;
                        coin.Root.gameObject.SetActive(false);
                        continue;
                    }
                    coin.Position += riderVelocity * dt;
                    coin.Root.position = coin.Position + Vector3.up * (0.8f * t);
                    coin.Root.localScale = Vector3.one * (1f + 0.5f * t) * (1f - t * t);
                    coin.Root.rotation = Quaternion.Euler(0f, _spin * 4f, 0f);
                }
            }
        }

        private void Take(Coin coin, float now)
        {
            coin.TakenTime = now;
            coin.Popping = true;
            coin.Attracted = false;
            Remaining--;
            Collected?.Invoke();
        }

        private static float SqrDistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            float t = len2 > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2) : 0f;
            return (a + ab * t - p).sqrMagnitude;
        }

        // ------------------------------------------------------------------ Placement

        private bool EnsureAssets()
        {
            if (_mesh != null) return true;
            if (coinMaterial == null)
            {
                Debug.LogWarning("[SnowRush] CoinField : matériau des pièces manquant, aucune pièce placée.", this);
                return false;
            }
            _mesh = CoinMesh.Create();
            _materials = new[] { coinMaterial, coinFaceMaterial != null ? coinFaceMaterial : coinMaterial };
            return true;
        }

        private void Build()
        {
            // Sans piste : pièces ajoutées par le jeu (mode Sans fin).
            if (slope == null || !EnsureAssets()) return;

            var rnd = new System.Random(seed);
            var zones = new List<Vector2>();
            if (kickers != null)
            {
                foreach (var kicker in kickers.GetComponentsInChildren<KickerRamp>())
                {
                    float kz = slope.transform.InverseTransformPoint(kicker.transform.position).z;
                    zones.Add(new Vector2(kz - 25f, kz + kicker.length + 45f));
                    if (kz < lastLineDistance) PlaceKickerCoins(kicker);
                }
            }

            // Lignes au sol, en évitant les zones des tremplins.
            float half = slope.rideableWidth * 0.5f - 6f;
            float lineLength = (coinsPerLine - 1) * 4f;
            int pattern = 0;
            for (float z = firstLineDistance; z + lineLength <= lastLineDistance; z += lineSpacing)
            {
                if (InZone(zones, z) || InZone(zones, z + lineLength)) continue;
                float x0 = Mathf.Lerp(-half * 0.6f, half * 0.6f, (float)rnd.NextDouble());
                for (int i = 0; i < coinsPerLine; i++)
                {
                    float u = i / (float)Mathf.Max(1, coinsPerLine - 1);
                    float x;
                    switch (pattern)
                    {
                        case 1: x = x0 + 6f * Mathf.Sin(u * Mathf.PI * 2f); break;   // en S
                        case 2: x = x0 + Mathf.Lerp(-8f, 8f, u); break;               // diagonale
                        case 3: x = x0 + Mathf.Lerp(8f, -8f, u); break;
                        default: x = x0; break;                                      // droite
                    }
                    TryPlaceOnGround(Mathf.Clamp(x, -half, half), z + i * 4f);
                }
                pattern = (pattern + 1) % 4;
            }
            Remaining = _coins.Count;
        }

        /// <summary>Trois pièces sur la rampe, puis quatre dans l'axe du décollage (trajectoire à vitesse moyenne).</summary>
        private void PlaceKickerCoins(KickerRamp kicker)
        {
            KickerCoinPositions(kicker, 17f, _kickerCoins);
            foreach (var p in _kickerCoins) TryPlaceAt(p);
        }

        private void KickerCoinPositions(KickerRamp kicker, float takeoffSpeed, List<Vector3> output)
        {
            output.Clear();
            Transform t = kicker.transform;
            for (int i = 1; i <= 3; i++)
            {
                float u = i / 4f;
                output.Add(t.TransformPoint(new Vector3(0f, kicker.height * u * u, kicker.length * u)) + t.up * coinHeight);
            }

            float angle = kicker.TakeoffAngle * Mathf.Deg2Rad;
            Vector3 dir = t.TransformDirection(new Vector3(0f, Mathf.Sin(angle), Mathf.Cos(angle)));
            Vector3 lip = t.TransformPoint(new Vector3(0f, kicker.height, kicker.length)) + t.up * coinHeight;
            float gravity = player != null && player.Simulation != null ? player.Simulation.Config.AirGravity : 20f;
            takeoffSpeed = Mathf.Max(5f, takeoffSpeed);
            for (int i = 1; i <= 4; i++)
            {
                float d = i * 2.8f;
                float time = d / takeoffSpeed;
                output.Add(lip + dir * d + Vector3.down * (0.5f * gravity * time * time));
            }
        }

        private void TryPlaceOnGround(float localX, float localZ)
        {
            Vector3 guess = slope.SampleWorld(localX, localZ);
            Vector3 ground = guess;
            if (Physics.Raycast(guess + Vector3.up * 30f, Vector3.down, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Obstacle>() != null) return;
                ground = hit.point;
            }
            TryPlaceAt(ground + Vector3.up * coinHeight);
        }

        private void TryPlaceAt(Vector3 position)
        {
            int n = Physics.OverlapSphereNonAlloc(position, 1.4f, _overlaps, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
                if (_overlaps[i].GetComponentInParent<Obstacle>() != null) return;
            AddCoin(position);
        }

        private void AddCoin(Vector3 position)
        {
            var coin = CreateCoin();
            coin.Root.position = position;
            coin.Root.gameObject.SetActive(true);
            coin.Home = coin.Position = position;
            coin.Phase = _coins.Count * 0.7f;
            _coins.Add(coin);
        }

        private Coin CreateCoin()
        {
            var root = new GameObject("Coin").transform;
            root.gameObject.SetActive(false);
            root.SetParent(transform, false);

            var visual = new GameObject("Visual", typeof(MeshFilter), typeof(MeshRenderer));
            visual.transform.SetParent(root, false);
            visual.transform.localScale = Vector3.one * coinDiameter; // pièce debout (axe Z), tourne autour de Y
            visual.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = _materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (cullScreenHeight > 0f)
            {
                // Pièces lointaines non dessinées : des centaines de pièces en mode Sans fin, deux matériaux chacune.
                var lod = root.gameObject.AddComponent<LODGroup>();
                lod.localReferencePoint = Vector3.zero;
                lod.size = coinDiameter;
                lod.SetLODs(new[] { new LOD(cullScreenHeight, new Renderer[] { renderer }) });
            }
            return new Coin { Root = root };
        }

        private static bool InZone(List<Vector2> zones, float z)
        {
            foreach (var zone in zones)
                if (z >= zone.x && z <= zone.y) return true;
            return false;
        }
    }
}
