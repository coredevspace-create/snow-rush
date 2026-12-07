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

        /// <summary>Une pièce vient d'être ramassée.</summary>
        public event Action Collected;
        public int Total => _coins.Count;
        public int Remaining { get; private set; }

        private sealed class Coin
        {
            public Transform Root;
            public Vector3 Home;
            public Vector3 Position;
            public float Phase;
            public bool Attracted;
            public float AttractTime;
            public float TakenTime = -1f;
        }

        private const float PopDuration = 0.25f;
        private readonly List<Coin> _coins = new List<Coin>();
        private readonly Collider[] _overlaps = new Collider[16];
        private Mesh _mesh;
        private Material[] _materials;
        private float _spin;
        private Vector3 _lastBody;
        private bool _hasLastBody;

        private void Start() => Build();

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
                coin.Attracted = false;
                coin.Position = coin.Home;
                coin.Root.position = coin.Home;
                coin.Root.localScale = Vector3.one;
                coin.Root.gameObject.SetActive(true);
            }
            Remaining = _coins.Count;
            _hasLastBody = false;
        }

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

            foreach (var coin in _coins)
            {
                if (coin.TakenTime < 0f)
                {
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
                else if (coin.Root.gameObject.activeSelf)
                {
                    // Petit envol en tournant vite, puis disparition.
                    float t = (now - coin.TakenTime) / PopDuration;
                    if (t >= 1f)
                    {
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

        private void Build()
        {
            if (slope == null || coinMaterial == null)
            {
                Debug.LogWarning("[SnowRush] CoinField : piste ou matériau des pièces manquant, aucune pièce placée.", this);
                return;
            }
            _mesh = CoinMesh.Create();
            _materials = new[] { coinMaterial, coinFaceMaterial != null ? coinFaceMaterial : coinMaterial };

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
            Transform t = kicker.transform;
            for (int i = 1; i <= 3; i++)
            {
                float u = i / 4f;
                TryPlaceAt(t.TransformPoint(new Vector3(0f, kicker.height * u * u, kicker.length * u)) + t.up * coinHeight);
            }

            float angle = kicker.TakeoffAngle * Mathf.Deg2Rad;
            Vector3 dir = t.TransformDirection(new Vector3(0f, Mathf.Sin(angle), Mathf.Cos(angle)));
            Vector3 lip = t.TransformPoint(new Vector3(0f, kicker.height, kicker.length)) + t.up * coinHeight;
            float gravity = player != null && player.Simulation != null ? player.Simulation.Config.AirGravity : 20f;
            const float takeoffSpeed = 17f;
            for (int i = 1; i <= 4; i++)
            {
                float d = i * 2.8f;
                float time = d / takeoffSpeed;
                TryPlaceAt(lip + dir * d + Vector3.down * (0.5f * gravity * time * time));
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
            var root = new GameObject("Coin").transform;
            root.SetParent(transform, false);
            root.position = position;

            var visual = new GameObject("Visual", typeof(MeshFilter), typeof(MeshRenderer));
            visual.transform.SetParent(root, false);
            visual.transform.localScale = Vector3.one * coinDiameter; // pièce debout (axe Z), tourne autour de Y
            visual.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = _materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _coins.Add(new Coin { Root = root, Home = position, Position = position, Phase = _coins.Count * 0.7f });
        }

        private static bool InZone(List<Vector2> zones, float z)
        {
            foreach (var zone in zones)
                if (z >= zone.x && z <= zone.y) return true;
            return false;
        }
    }
}
