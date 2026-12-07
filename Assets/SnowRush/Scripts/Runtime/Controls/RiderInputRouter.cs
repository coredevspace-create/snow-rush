using System.Collections.Generic;
using SnowRush.Data;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Controls
{
    /// <summary>
    /// Point d'entrée unique des commandes du rider : fusionne tactile et clavier et produit
    /// un <see cref="RiderInput"/> par frame. Plus tard : manette, IA, rejeu réseau.
    /// </summary>
    public sealed class RiderInputRouter : MonoBehaviour
    {
        [SerializeField] private ControlSettings controlSettings;
        [Tooltip("En éditeur, la souris simule un doigt.")]
        [SerializeField] private bool emulateTouchWithMouse = true;
        [SerializeField] private bool enableKeyboard = true;

        private readonly List<TouchSample> _touches = new List<TouchSample>(8);
        private RiderGestureInput _gestures;
        private readonly KeyboardRiderInput _keyboard = new KeyboardRiderInput();

        /// <summary>Désactive les commandes (menus, pause, cinématique).</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>Réglage du joueur : inverse backflip et frontflip.</summary>
        public bool InvertFlip { get; set; }

        /// <summary>Réglage du joueur : multiplie la sensibilité de la direction tactile (0,5 → 2).</summary>
        public float SteerSensitivity
        {
            get => _gestures != null ? _gestures.UserSensitivity : 1f;
            set { if (_gestures != null) _gestures.UserSensitivity = Mathf.Clamp(value, 0.5f, 2f); }
        }

        private bool _buttonJump;
        private float _buttonGrabUntil = -1f;

        /// <summary>
        /// Bouton figure de l'interface : <paramref name="jump"/> à l'appui au sol, <paramref name="grab"/> tant que
        /// le bouton est tenu en l'air. Pris en compte à la lecture suivante.
        /// </summary>
        public void TrickButton(bool jump, bool grab)
        {
            if (jump) _buttonJump = true;
            if (grab) _buttonGrabUntil = Time.unscaledTime + 0.1f;
        }

        public ControlSettings ControlSettings
        {
            get => controlSettings;
            set { controlSettings = value; if (_gestures != null) _gestures.Settings = value; }
        }

        public RiderGestureInput Gestures => _gestures;

        private void Awake()
        {
#if UNITY_EDITOR
            if (controlSettings == null)
                controlSettings = UnityEditor.AssetDatabase.LoadAssetAtPath<ControlSettings>(
                    "Assets/SnowRush/Settings/Gameplay/Controls_Default.asset");
#endif
            if (controlSettings == null) controlSettings = ScriptableObject.CreateInstance<ControlSettings>();
            _gestures = new RiderGestureInput(controlSettings);
        }

        /// <summary>Lit les périphériques. À appeler une fois par frame par le PlayerController.</summary>
        public RiderInput Sample(bool airborne)
        {
            bool buttonJump = _buttonJump;
            bool buttonGrab = Time.unscaledTime < _buttonGrabUntil;
            _buttonJump = false;
            if (!InputEnabled)
            {
                _gestures.Clear();
                _buttonGrabUntil = -1f;
                return RiderInput.None;
            }

            TouchReader.Read(_touches, emulateTouchWithMouse && Application.isEditor);
            var screen = new Vector2(Screen.width, Screen.height);
            _gestures.Update(_touches, Time.unscaledTime, Time.unscaledDeltaTime, airborne, screen);
            if (enableKeyboard) _keyboard.Update(Time.unscaledDeltaTime, airborne);

            float flip = Pick(_gestures.Flip, enableKeyboard ? _keyboard.Flip : 0f);
            return new RiderInput
            {
                Steer = Pick(_gestures.Steer, enableKeyboard ? _keyboard.Steer : 0f),
                JumpPressed = _gestures.JumpPressed || (enableKeyboard && _keyboard.JumpPressed) || (buttonJump && !airborne),
                Brake = Mathf.Max(_gestures.Brake, enableKeyboard ? _keyboard.Brake : 0f),
                Spin = Pick(_gestures.Spin, enableKeyboard ? _keyboard.Spin : 0f),
                Flip = InvertFlip ? -flip : flip,
                Grab = _gestures.Grab || (enableKeyboard && _keyboard.Grab) || (buttonGrab && airborne),
            };
        }

        public void NotifyTakeoff() => _gestures?.NotifyTakeoff();
        public void NotifyLanding() => _gestures?.NotifyLanding();

        private static float Pick(float a, float b) => Mathf.Abs(a) >= Mathf.Abs(b) ? a : b;
    }
}
