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
    ///
    /// En l'air (référence remise à zéro au décollage)
    /// - Glisser à gauche / droite : spin.
    /// - Glisser vers le haut / bas : backflip / frontflip.
    /// - Poser un nouveau doigt et le maintenir immobile : grab (à relâcher avant la réception).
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
            public bool SwipeConsumed;
            public bool MovedSinceAirAnchor;
            public readonly List<(float time, Vector2 pos)> History = new List<(float, Vector2)>(16);
        }

        private readonly Dictionary<int, Finger> _fingers = new Dictionary<int, Finger>();
        private readonly List<int> _toRemove = new List<int>();
        private int _steerFingerId = int.MinValue;
        private float _steer;

        public ControlSettings Settings { get; set; }

        public float Steer => _steer;
        public bool JumpPressed { get; private set; }
        public float Spin { get; private set; }
        public float Flip { get; private set; }
        public bool Grab { get; private set; }
        public bool HasActiveTouch => _fingers.Count > 0;

        public RiderGestureInput(ControlSettings settings) => Settings = settings;

        /// <summary>À appeler au décollage : les gestes en l'air sont mesurés à partir de cet instant.</summary>
        public void NotifyTakeoff()
        {
            foreach (var f in _fingers.Values)
            {
                f.AirAnchor = f.Position;
                f.MovedSinceAirAnchor = false;
            }
        }

        /// <summary>À appeler à la réception : la direction repart du neutre pour éviter un écart brutal.</summary>
        public void NotifyLanding()
        {
            foreach (var f in _fingers.Values) f.SteerAnchor = f.Position;
        }

        public void Update(List<TouchSample> touches, float time, float dt, bool airborne, Vector2 screenSize)
        {
            JumpPressed = false;
            if (Settings == null) return;
            float w = Mathf.Max(1f, screenSize.x);
            float h = Mathf.Max(1f, screenSize.y);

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
                    if (f.BeganInAir && airborne) continue;
                    if (f.BeganTime < oldest) { oldest = f.BeganTime; _steerFingerId = f.Id; }
                }
                if (_fingers.TryGetValue(_steerFingerId, out var sf)) sf.SteerAnchor = sf.Position;
            }

            UpdateSteer(w, dt);
            if (!airborne) DetectJumpSwipe(h);
            UpdateAir(airborne, time, h);
        }

        private void UpdateSteer(float screenWidth, float dt)
        {
            if (!_fingers.TryGetValue(_steerFingerId, out var f))
            {
                _steer = Mathf.MoveTowards(_steer, 0f, Settings.steerReleaseRate * dt);
                return;
            }

            float range = Settings.steerRange * screenWidth / Mathf.Max(0.1f, Settings.steerSensitivity);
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
                if (f.History.Count < 2) continue;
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
                    f.History.Clear();
                }
            }
        }

        private void UpdateAir(bool airborne, float time, float screenHeight)
        {
            Spin = Flip = 0f;
            Grab = false;
            if (!airborne) return;

            float range = Settings.airRange * screenHeight;
            float best = 0f;
            foreach (var f in _fingers.Values)
            {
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
                    Spin = Mathf.Clamp(d.x / range, -1f, 1f);
                    float flip = Mathf.Clamp(d.y / range, -1f, 1f);
                    Flip = Settings.invertFlip ? -flip : flip;
                }
            }
        }

        public void Clear()
        {
            _fingers.Clear();
            _steerFingerId = int.MinValue;
            _steer = 0f;
            JumpPressed = false;
            Spin = Flip = 0f;
            Grab = false;
        }
    }
}
