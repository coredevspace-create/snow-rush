using System.Collections.Generic;
using SnowRush.Data;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Controls
{
    /// <summary>
    /// Transforme les gestes tactiles en intentions de pilotage, sans aucun bouton à l'écran :
    ///
    /// Au sol
    /// - Glisser horizontalement : diriger. Le point de référence "suit" le doigt (joystick flottant),
    ///   ce qui permet d'inverser instantanément la direction sans revenir au point de départ.
    /// - Maintenir le doigt décalé : virage maintenu. Décalage maximal : virage serré (dérapage).
    /// - Swipe rapide vers le haut : saut.
    /// - Glisser vers le bas et maintenir : freinage (planche en travers). Plus le doigt descend, plus on freine ;
    ///   remonter ou lever le doigt arrête le freinage.
    ///
    /// En l'air (référence remise à zéro au décollage ; la fin du geste de saut est ignorée)
    /// - Glisser à gauche / droite : spin (tant que le geste est maintenu).
    /// - Glisser vers le haut / bas : backflip / frontflip. Un geste = un tour complet, qui va jusqu'au bout ;
    ///   un nouveau geste dans le même sens pendant le tour en enchaîne un autre.
    /// - Poser un nouveau doigt et le maintenir immobile : grab (à relâcher avant la réception).
    ///
    /// Un doigt posé sur un bouton de l'interface (pause...) est ignoré pendant toute sa durée.
    /// </summary>
    public sealed class RiderGestureInput
    {
        private sealed class Finger
        {
            public int Id;
            public Vector2 Position;
            public Vector2 SteerAnchor;
            public Vector2 AirAnchor;
            public float BeganTime;
            public bool BeganInAir;
            public bool Ignored;
            public bool SwipeConsumed;
            public bool MovedSinceAirAnchor;
            public bool Braking;
            public float BrakeAnchorY;
            public float FlipLatchTime = -1f;
            public float FlipLatchDir;
            public readonly List<(float time, Vector2 pos)> History = new List<(float, Vector2)>(16);
        }

        /// <summary>Durée minimale (s) pendant laquelle un geste de flip est transmis avant de réarmer le doigt.</summary>
        private const float FlipLatchDuration = 0.06f;

        private readonly Dictionary<int, Finger> _fingers = new Dictionary<int, Finger>();
        private readonly List<int> _toRemove = new List<int>();
        private int _steerFingerId = int.MinValue;
        private float _steer;
        private bool _takeoffPending, _landingPending;
        private float _airGraceUntil = -1f;
        private float _brakeGraceUntil = -1f;

        public ControlSettings Settings { get; set; }

        public float Steer => _steer;

        /// <summary>Sensibilité choisie par le joueur (multiplie celle des réglages).</summary>
        public float UserSensitivity { get; set; } = 1f;

        /// <summary>Déplacement horizontal du doigt (pixels) qui donne un virage complet.</summary>
        public float SteerRangePixels(float screenWidth)
            => Settings.steerRange * screenWidth / Mathf.Max(0.1f, Settings.steerSensitivity * UserSensitivity);
        public bool JumpPressed { get; private set; }
        /// <summary>Freinage demandé (0..1), au sol uniquement.</summary>
        public float Brake { get; private set; }
        public float Spin { get; private set; }
        public float Flip { get; private set; }
        public bool Grab { get; private set; }
        public bool HasActiveTouch => _fingers.Count > 0;

        public RiderGestureInput(ControlSettings settings) => Settings = settings;

        /// <summary>
        /// Doigt de direction (joystick flottant) pour l'affichage : point de référence et position actuelle,
        /// en pixels d'écran (origine en bas à gauche).
        /// </summary>
        public bool TryGetSteerFinger(out Vector2 anchor, out Vector2 position)
        {
            if (_fingers.TryGetValue(_steerFingerId, out var f))
            {
                anchor = new Vector2(f.SteerAnchor.x, f.Braking ? f.BrakeAnchorY : f.SteerAnchor.y);
                position = f.Position;
                return true;
            }
            anchor = position = Vector2.zero;
            return false;
        }

        /// <summary>À appeler au décollage : les gestes en l'air sont mesurés à partir de cet instant.</summary>
        public void NotifyTakeoff()
        {
            _takeoffPending = true;
            foreach (var f in _fingers.Values)
            {
                f.AirAnchor = f.Position;
                f.MovedSinceAirAnchor = false;
                f.FlipLatchTime = -1f;
                f.Braking = false;
            }
        }

        /// <summary>À appeler à la réception : la direction repart du neutre pour éviter un écart brutal.</summary>
        public void NotifyLanding()
        {
            _landingPending = true;
            foreach (var f in _fingers.Values)
            {
                f.SteerAnchor = f.Position;
                f.Braking = false;
                f.History.Clear();
            }
        }

        public void Update(List<TouchSample> touches, float time, float dt, bool airborne, Vector2 screenSize)
        {
            JumpPressed = false;
            if (Settings == null) return;
            float w = Mathf.Max(1f, screenSize.x);
            float h = Mathf.Max(1f, screenSize.y);

            if (_takeoffPending) { _takeoffPending = false; _airGraceUntil = time + Settings.airGestureGrace; }
            if (_landingPending) { _landingPending = false; _brakeGraceUntil = time + Settings.brakeLandingGrace; }

            // --- Suivi des doigts (apparition / disparition).
            foreach (var id in _fingers.Keys) _toRemove.Add(id);
            foreach (var t in touches)
            {
                _toRemove.Remove(t.Id);
                if (!_fingers.TryGetValue(t.Id, out var f))
                {
                    f = new Finger
                    {
                        Id = t.Id,
                        Position = t.Position,
                        SteerAnchor = t.Position,
                        AirAnchor = t.Position,
                        BeganTime = time,
                        BeganInAir = airborne,
                        Ignored = UiTouchBlocker.Contains(t.Position),
                    };
                    _fingers.Add(t.Id, f);
                }
                f.Position = t.Position;
                f.History.Add((time, t.Position));
                while (f.History.Count > 0 && time - f.History[0].time > Settings.swipeWindow) f.History.RemoveAt(0);
            }
            foreach (var id in _toRemove)
            {
                _fingers.Remove(id);
                if (id == _steerFingerId) _steerFingerId = int.MinValue;
            }
            _toRemove.Clear();

            // Le doigt de direction est le plus ancien doigt posé au sol.
            if (!_fingers.ContainsKey(_steerFingerId))
            {
                _steerFingerId = int.MinValue;
                float oldest = float.MaxValue;
                foreach (var f in _fingers.Values)
                {
                    if (f.Ignored || (f.BeganInAir && airborne)) continue;
                    if (f.BeganTime < oldest) { oldest = f.BeganTime; _steerFingerId = f.Id; }
                }
                if (_fingers.TryGetValue(_steerFingerId, out var sf)) sf.SteerAnchor = sf.Position;
            }

            UpdateSteer(w, dt);
            if (!airborne)
            {
                DetectJumpSwipe(h);
                UpdateBrake(h, time);
            }
            else
            {
                Brake = 0f;
            }
            UpdateAir(airborne, time, h);
        }

        private void UpdateSteer(float screenWidth, float dt)
        {
            if (!_fingers.TryGetValue(_steerFingerId, out var f))
            {
                _steer = Mathf.MoveTowards(_steer, 0f, Settings.steerReleaseRate * dt);
                return;
            }

            float range = SteerRangePixels(screenWidth);
            float dx = f.Position.x - f.SteerAnchor.x;
            if (Mathf.Abs(dx) > range)
            {
                // Joystick flottant : la référence suit le doigt au-delà de la course maximale.
                f.SteerAnchor.x = f.Position.x - Mathf.Sign(dx) * range;
                dx = Mathf.Sign(dx) * range;
            }

            float raw = dx / range;
            float mag = Mathf.Abs(raw);
            mag = mag <= Settings.steerDeadZone ? 0f : (mag - Settings.steerDeadZone) / (1f - Settings.steerDeadZone);
            _steer = Mathf.Sign(raw) * Mathf.Pow(mag, Settings.steerExponent);
        }

        private void DetectJumpSwipe(float screenHeight)
        {
            foreach (var f in _fingers.Values)
            {
                if (f.Ignored || f.History.Count < 2) continue;
                var first = f.History[0];
                var last = f.History[f.History.Count - 1];
                float span = Mathf.Max(1e-3f, last.time - first.time);
                Vector2 d = last.pos - first.pos;
                float dyNorm = d.y / screenHeight;

                if (f.SwipeConsumed)
                {
                    // Nouveau swipe possible une fois le doigt redescendu ou stabilisé.
                    if (dyNorm < Settings.swipeMinDistance * 0.25f) f.SwipeConsumed = false;
                    continue;
                }

                bool fastEnough = dyNorm / span >= Settings.swipeMinSpeed;
                bool longEnough = dyNorm >= Settings.swipeMinDistance;
                bool vertical = d.y > Mathf.Abs(d.x) * Settings.swipeVerticality;
                if (fastEnough && longEnough && vertical)
                {
                    JumpPressed = true;
                    f.SwipeConsumed = true;
                    f.Braking = false;
                    f.History.Clear();
                }
            }
        }

        /// <summary>
        /// Freinage : un geste franc vers le bas l'enclenche (une lente dérive du pouce ne freine pas) ;
        /// il dure tant que le doigt reste plus bas que le début du geste.
        /// </summary>
        private void UpdateBrake(float screenHeight, float time)
        {
            Brake = 0f;
            foreach (var f in _fingers.Values)
            {
                if (f.Ignored) continue;
                if (!f.Braking && time >= _brakeGraceUntil && f.History.Count >= 2)
                {
                    var first = f.History[0];
                    var last = f.History[f.History.Count - 1];
                    float span = Mathf.Max(1e-3f, last.time - first.time);
                    Vector2 d = last.pos - first.pos;
                    float down = -d.y / screenHeight;
                    bool fastEnough = down / span >= Settings.brakeSwipeMinSpeed;
                    bool longEnough = down >= Settings.brakeSwipeMinDistance;
                    bool vertical = -d.y > Mathf.Abs(d.x) * Settings.swipeVerticality;
                    if (fastEnough && longEnough && vertical)
                    {
                        f.Braking = true;
                        f.BrakeAnchorY = first.pos.y;
                    }
                }
                if (!f.Braking) continue;

                float below = (f.BrakeAnchorY - f.Position.y) / screenHeight;
                if (below < Settings.brakeSwipeMinDistance * 0.5f)
                {
                    f.Braking = false; // doigt remonté : on relâche le frein
                    continue;
                }
                float amount = Mathf.Clamp01(below / Mathf.Max(0.01f, Settings.brakeFullDistance));
                Brake = Mathf.Max(Brake, Mathf.Lerp(0.5f, 1f, amount));
            }
        }

        private void UpdateAir(bool airborne, float time, float screenHeight)
        {
            Spin = Flip = 0f;
            Grab = false;
            if (!airborne) return;

            // Juste après le décollage, le doigt termine souvent son geste de saut : on le suit sans en tenir compte.
            bool grace = time < _airGraceUntil;

            float range = Settings.airRange * screenHeight;
            float best = 0f;
            Finger dominant = null;
            foreach (var f in _fingers.Values)
            {
                if (f.Ignored) continue;
                if (grace && !f.BeganInAir)
                {
                    f.AirAnchor = f.Position;
                    continue;
                }

                Vector2 d = f.Position - f.AirAnchor;
                if (d.magnitude > Settings.grabMaxMovement * screenHeight) f.MovedSinceAirAnchor = true;

                if (f.BeganInAir && !f.MovedSinceAirAnchor && time - f.BeganTime >= Settings.grabHoldDelay)
                {
                    Grab = true;
                    continue;
                }

                if (d.sqrMagnitude > best)
                {
                    best = d.sqrMagnitude;
                    dominant = f;
                }
            }
            if (dominant == null) return;

            Vector2 delta = dominant.Position - dominant.AirAnchor;
            Spin = Mathf.Clamp(delta.x / range, -1f, 1f);
            float flip = Mathf.Clamp(delta.y / range, -1f, 1f);
            if (Settings.invertFlip) flip = -flip;

            // Flip engagé : le geste est transmis franchement pendant un court instant (la simulation lance le tour),
            // puis la référence verticale est replacée sous le doigt pour qu'un nouveau geste puisse enchaîner un tour.
            if (dominant.FlipLatchTime >= 0f)
            {
                if (time - dominant.FlipLatchTime < FlipLatchDuration)
                {
                    flip = dominant.FlipLatchDir;
                }
                else
                {
                    dominant.FlipLatchTime = -1f;
                    dominant.AirAnchor.y = dominant.Position.y;
                    flip = 0f;
                }
            }
            else if (Mathf.Abs(flip) >= AirRotationTracker.FlipTriggerThreshold)
            {
                dominant.FlipLatchTime = time;
                dominant.FlipLatchDir = Mathf.Sign(flip);
                flip = dominant.FlipLatchDir;
            }
            Flip = flip;
        }

        public void Clear()
        {
            _fingers.Clear();
            _steerFingerId = int.MinValue;
            _steer = 0f;
            JumpPressed = false;
            Brake = 0f;
            Spin = Flip = 0f;
            Grab = false;
        }
    }
}
