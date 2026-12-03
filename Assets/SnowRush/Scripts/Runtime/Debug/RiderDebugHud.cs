using SnowRush.Player;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.DebugTools
{
    /// <summary>
    /// Affichage de développement (PAS l'interface finale) : vitesse, état, dernière réception,
    /// rotations, FPS. Sert à régler la glisse. Désactivable avec F1 / tap à trois doigts.
    /// </summary>
    public sealed class RiderDebugHud : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private bool visible = true;

        private string _lastLanding = "-";
        private float _lastLandingTime = -10f;
        private float _fps;
        private GUIStyle _style, _big;

        private void OnEnable()
        {
            if (player != null) player.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (player != null) player.Landed -= OnLanded;
        }

        private void OnLanded(LandingResult r)
        {
            if (r.IsSmallHop) return;
            string spin = r.SpinDegrees != 0 ? $"{Mathf.Abs(r.SpinDegrees)} " : "";
            string flip = r.Flips > 0 ? $"backflip x{r.Flips} " : (r.Flips < 0 ? $"frontflip x{-r.Flips} " : "");
            string grab = r.GrabCount > 0 ? "grab " : "";
            _lastLanding = $"{r.Quality.ToString().ToUpperInvariant()}  {spin}{flip}{grab}({r.AirTime:0.00}s, impact {r.ImpactSpeed:0.0} m/s){(r.Switch ? " SWITCH" : "")}";
            _lastLandingTime = Time.time;
        }

        private void Update()
        {
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(1e-4f, Time.unscaledDeltaTime), 0.05f);
            if (GetTouchCount() >= 3) visible = !visible;
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) visible = !visible;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(KeyCode.F1)) visible = !visible;
#endif
        }

        private static int GetTouchCount()
        {
#if SNOWRUSH_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts == null) return 0;
            int active = 0;
            bool began = false;
            foreach (var t in ts.touches)
            {
                if (t.press.isPressed) active++;
                if (t.press.wasPressedThisFrame) began = true;
            }
            return began ? active : 0;
#elif ENABLE_LEGACY_INPUT_MANAGER
            int began = 0;
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                if (UnityEngine.Input.GetTouch(i).phase == TouchPhase.Began) began++;
            return began > 0 ? UnityEngine.Input.touchCount : 0;
#else
            return 0;
#endif
        }

        private void OnGUI()
        {
            if (!visible || player == null || player.Simulation == null) return;
            var sim = player.Simulation;
            float scale = Mathf.Max(1f, Screen.height / 720f);
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                _style.normal.textColor = Color.white;
                _big = new GUIStyle(_style) { fontSize = 30, fontStyle = FontStyle.Bold };
            }

            var m = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(8, 8, 430, 170), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(16, 12, 420, 170));
            GUILayout.Label("DEV — Phase 1 (réglage de la glisse)", _style);
            GUILayout.Label($"{sim.Speed * 3.6f:0} km/h", _big);
            GUILayout.Label($"État : {sim.Phase}{(sim.IsSwitch ? " (switch)" : "")}   Carving : {sim.CarveIntensity:0.00}   Dérapage : {sim.SkidIntensity:0.00}", _style);
            if (sim.Phase == RiderPhase.Airborne)
                GUILayout.Label($"Vol {sim.AirTime:0.00}s  Spin {sim.Air.SpinAngle:0}°  Flip {sim.Air.FlipAngle:0}°{(sim.Air.IsGrabbing ? "  GRAB" : "")}", _style);
            else
                GUILayout.Label($"Réception : {(Time.time - _lastLandingTime < 4f ? _lastLanding : "-")}", _style);
            GUILayout.Label($"{_fps:0} FPS", _style);
            GUILayout.EndArea();
            GUI.matrix = m;
        }
    }
}
