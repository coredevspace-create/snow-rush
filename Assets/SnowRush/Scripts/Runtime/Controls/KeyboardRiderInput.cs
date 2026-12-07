using UnityEngine;
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SnowRush.Controls
{
    /// <summary>
    /// Contrôles clavier pour tester dans l'éditeur (et futur support PC/manette) :
    /// Q/D ou A/D ou flèches = diriger (Maj = virage serré), Espace = saut, bas (S) = freiner,
    /// en l'air : gauche/droite = spin, haut/bas (Z/W, S) = backflip/frontflip (un appui = un tour), J ou E = grab
    /// (seul = Indy ; avec droite = Mute, gauche = Method ; pendant un flip = Tail ou Nose).
    /// </summary>
    public sealed class KeyboardRiderInput
    {
        private float _steer;

        public float Steer => _steer;
        public bool JumpPressed { get; private set; }
        public float Brake { get; private set; }
        public float Spin { get; private set; }
        public float Flip { get; private set; }
        public bool Grab { get; private set; }

        /// <summary>Vitesse de montée de la direction au clavier (1/s) : simule un geste analogique.</summary>
        public float SteerRampRate = 4.5f;

        public void Update(float dt, bool airborne)
        {
            ReadKeys(out bool left, out bool right, out bool up, out bool down, out bool shift, out bool jump, out bool grab);

            float target = ((right ? 1f : 0f) - (left ? 1f : 0f)) * (shift ? 1f : 0.7f);
            if (airborne) target = 0f;
            _steer = Mathf.MoveTowards(_steer, target, SteerRampRate * dt);

            JumpPressed = jump && !airborne;
            Brake = !airborne && down ? 1f : 0f;
            Spin = airborne ? (right ? 1f : 0f) - (left ? 1f : 0f) : 0f;
            Flip = airborne ? (up ? 1f : 0f) - (down ? 1f : 0f) : 0f;
            Grab = airborne && grab;
        }

        private static void ReadKeys(out bool left, out bool right, out bool up, out bool down, out bool shift, out bool jump, out bool grab)
        {
            left = right = up = down = shift = jump = grab = false;
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return;
            // Les touches sont référencées par position physique (QWERTY) : A = Q en AZERTY, W = Z.
            left = k.aKey.isPressed || k.leftArrowKey.isPressed;
            right = k.dKey.isPressed || k.rightArrowKey.isPressed;
            up = k.wKey.isPressed || k.upArrowKey.isPressed;
            down = k.sKey.isPressed || k.downArrowKey.isPressed;
            shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            jump = k.spaceKey.wasPressedThisFrame;
            grab = k.jKey.isPressed || k.eKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            left = UnityEngine.Input.GetKey(KeyCode.A) || UnityEngine.Input.GetKey(KeyCode.Q) || UnityEngine.Input.GetKey(KeyCode.LeftArrow);
            right = UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.RightArrow);
            up = UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.Z) || UnityEngine.Input.GetKey(KeyCode.UpArrow);
            down = UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.DownArrow);
            shift = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
            jump = UnityEngine.Input.GetKeyDown(KeyCode.Space);
            grab = UnityEngine.Input.GetKey(KeyCode.J) || UnityEngine.Input.GetKey(KeyCode.E);
#endif
        }
    }
}
