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
    /// Ramassage par distance au corps du rider (aucun collider, aucune physique).
    /// </summary>
    public sealed class CoinField : MonoBehaviour
    {
        [SerializeField] private SlopeTerrain slope;
        [Tooltip("Parent des tremplins (KickerRamp).")]
        [SerializeField] private Transform kickers;
        [SerializeField] private PlayerController player;
        [SerializeField] private Material coinMaterial;
        [SerializeField] private int seed = 2024;

        [Header("Placement")]
        [Tooltip("Distance entre deux lignes de pièces au sol (m).")]
        [SerializeField] private float lineSpacing = 55f;
        [SerializeField] private float firstLineDistance = 60f;
        [Tooltip("Aucune pièce au-delà (m) : la ligne d'arrivée est plus bas.")]
        [SerializeField] private float lastLineDistance = 1200f;
        [SerializeField] private int coinsPerLine = 7;
        [SerializeField] private float coinHeight = 0.9f;

        [Header("Ramassage")]
        [SerializeField] private float pickupRadius = 1.4f;
        [SerializeField] private float coinDiameter = 0.8f;

        /// <summary>Une pièce vient d'être ramassée.</summary>
        public event Action Collected;
        public int Total => _coins.Count;
        public int Remaining { get; private set; }

        private sealed class Coin
        {
            public Transform Root;
            public Vector3 Home;
            public float TakenTime = -1f;
        }

        private const float PopDuration = 0.3f;
        private readonly List<Coin> _coins = new List<Coin>();
        private readonly Collider[] _overlaps = new Collider[16];
        private Mesh _mesh;
        private float _spin;

        private void Start() => Build();

        /// <summary>Remet toutes les pièces en place (nouvelle descente).</summary>
        public void ResetAll()
        {
            foreach (var coin in _coins)
            {
                coin.TakenTime = -1f;
                coin.Root.position = coin.Home;
                coin.Root.localScale = Vector3.one;
                coin.Root.gameObject.SetActive(true);
            }
            Remaining = _coins.Count;
        }

        private void Update()
        {
            if (_coins.Count == 0) return;
            float now = Time.time;
            _spin = (_spin + Time.deltaTime * 200f) % 360f;
            Quaternion spin = Quaternion.Euler(0f, _spin, 0f);
            bool canPick = player != null && player.enabled && !player.IsCrashed;
            Vector3 body = player != null ? player.transform.position + player.transform.up * coinHeight : Vector3.zero;
            float r2 = pickupRadius * pickupRadius;

            foreach (var coin in _coins)
            {
                if (coin.TakenTime < 0f)
                {
                    coin.Root.rotation = spin;
                    if (canPick && (coin.Home - body).sqrMagnitude < r2)
                    {
                        coin.TakenTime = now;
                        Remaining--;
                        Collected?.Invoke();
                    }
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
                    coin.Root.position = coin.Home + Vector3.up * (1.2f * t);
                    coin.Root.localScale = Vector3.one * (1f + 0.6f * t) * (1f - t * t);
                    coin.Root.rotation = Quaternion.Euler(0f, _spin * 4f, 0f);
                }
            }
        }

        // ------------------------------------------------------------------ Placement

        private void Build()
        {
            if (slope == null || coinMaterial == null)
            {
                Debug.LogWarning("[SnowRush] CoinField : piste ou matériau des pièces manquant, aucune pièce placée.", this);
                return;
            }
            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _mesh = primitive.GetComponent<MeshFilter>().sharedMesh;
            DestroyImmediate(primitive);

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
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // disque debout, face au rider
            visual.transform.localScale = new Vector3(coinDiameter, 0.04f, coinDiameter);
            visual.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = visual.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = coinMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _coins.Add(new Coin { Root = root, Home = position });
        }

        private static bool InZone(List<Vector2> zones, float z)
        {
            foreach (var zone in zones)
                if (z >= zone.x && z <= zone.y) return true;
            return false;
        }
    }
}
