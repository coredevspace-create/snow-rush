using SnowRush.CameraSystem;
using SnowRush.Game;
using SnowRush.Player;
using SnowRush.Simulation;
using SnowRush.Core;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Interface du jeu dans la scène : relie les écrans (<see cref="FrontEnd"/>, dessinés en IMGUI par
    /// <see cref="ImguiCanvas"/>) à la partie (<see cref="DescentGame"/>), au profil, à la caméra des menus, à la
    /// planche et à la tenue du rider.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class GameUi : MonoBehaviour, IGameSession
    {
        [SerializeField] private DescentGame game;
        [SerializeField] private RiderCameraController cameraController;
        [SerializeField] private BoardSkin boardSkin;
        [SerializeField] private RiderOutfit riderOutfit;

        private static readonly float[] CameraScales = { 1f, 0.8f, 1.28f };

        private readonly ImguiCanvas _canvas = new ImguiCanvas();
        private readonly FrontEnd _frontEnd = new FrontEnd();
        private int _trickSerial;
        private int _crashSerial;
        private TrickAward _lastTrick;
        private ShowcaseView _showcase = (ShowcaseView)(-1);
        private float _fps;
        private float _fpsTimer;
        private int _fpsFrames;
        private bool _subscribed;

        private void Awake()
        {
            useGUILayout = false;
        }

        private void Start()
        {
            if (game == null) game = FindAnyObjectByType<DescentGame>();
            if (cameraController == null) cameraController = FindAnyObjectByType<RiderCameraController>();
            if (game == null)
            {
                Debug.LogWarning("[SnowRush] GameUi : aucune partie (DescentGame) dans la scène.", this);
                enabled = false;
                return;
            }
            if (boardSkin == null && game.Player != null)
            {
                boardSkin = game.Player.GetComponent<BoardSkin>();
                if (boardSkin == null) boardSkin = game.Player.gameObject.AddComponent<BoardSkin>();
            }
            if (riderOutfit == null && game.Player != null)
            {
                riderOutfit = game.Player.GetComponent<RiderOutfit>();
                if (riderOutfit == null) riderOutfit = game.Player.gameObject.AddComponent<RiderOutfit>();
            }
            game.TrickLanded += OnTrick;
            game.Crashed += OnCrash;
            _subscribed = true;
            ApplySettings();
            PreviewBoard(null);
            PreviewRider(null);
        }

        private void OnDestroy()
        {
            if (!_subscribed || game == null) return;
            game.TrickLanded -= OnTrick;
            game.Crashed -= OnCrash;
        }

        private void OnTrick(TrickAward award)
        {
            _lastTrick = award;
            _trickSerial++;
        }

        private void OnCrash() => _crashSerial++;

        private void Update()
        {
            _canvas.SampleInput();
            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.5f)
            {
                _fps = _fpsFrames / _fpsTimer;
                _fpsFrames = 0;
                _fpsTimer = 0f;
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            _canvas.BeginDraw();
            _frontEnd.Draw(_canvas, this);
        }

        // ------------------------------------------------------------------ IGameSession

        public SessionPhase Phase
        {
            get
            {
                switch (game.Phase)
                {
                    case GamePhase.Countdown: return SessionPhase.Countdown;
                    case GamePhase.Running: return SessionPhase.Running;
                    case GamePhase.Finished: return SessionPhase.Finished;
                    default: return SessionPhase.Menu;
                }
            }
        }

        public bool Paused => game.Paused;
        public float PhaseTime => game.PhaseTime;
        public float CountdownLeft => game.CountdownLeft;
        public float RunTime => game.RunTime;
        public ScoreTracker Score => game.Score;
        public float SpeedKmh => game.SpeedKmh;
        public float Distance => game.Distance;
        public float FinishDistance => game.FinishDistance;
        public int CoinsTotal => game.CoinsTotal;
        public bool Airborne => game.Player != null && game.Player.IsAirborne;
        public int TrickSerial => _trickSerial;
        public TrickAward LastTrick => _lastTrick;
        public int CrashSerial => _crashSerial;
        public RunReport LastReport => game.LastReport;
        public RunRewards LastRewards => game.LastRewards;

        public int AbandonedCoins
        {
            get => game.AbandonedCoins;
            set => game.AbandonedCoins = value;
        }

        public PlayerProfile Profile => ProfileStore.Profile;
        public void SaveProfile() => ProfileStore.Save();

        public void ResetProgress()
        {
            ProfileStore.ResetProgress();
            ApplySettings();
            PreviewBoard(null);
            PreviewRider(null);
        }

        public void StartRun() => game.StartRun();
        public void ReturnToMenu() => game.ReturnToMenu();
        public void SetPaused(bool paused) => game.SetPaused(paused);

        public bool TryGetSteerFinger(out Vector2 anchor, out Vector2 finger)
        {
            var gestures = game.Player != null && game.Player.InputRouter != null ? game.Player.InputRouter.Gestures : null;
            if (gestures != null) return gestures.TryGetSteerFinger(out anchor, out finger);
            anchor = finger = Vector2.zero;
            return false;
        }

        public float SteerRangePixels
        {
            get
            {
                var gestures = game.Player != null && game.Player.InputRouter != null ? game.Player.InputRouter.Gestures : null;
                return gestures != null ? gestures.SteerRangePixels(Screen.width) : Screen.width * 0.16f;
            }
        }

        public void TrickButton(bool down, bool grab)
        {
            if (game.Player != null && game.Player.InputRouter != null) game.Player.InputRouter.TrickButton(down, grab);
        }

        public void PreviewBoard(string boardId)
        {
            if (boardSkin != null) boardSkin.Apply(string.IsNullOrEmpty(boardId) ? Profile.EquippedBoard : boardId);
        }

        public void PreviewRider(string riderId)
        {
            if (riderOutfit != null) riderOutfit.Apply(string.IsNullOrEmpty(riderId) ? Profile.EquippedRider : riderId);
        }

        public ShowcaseView Showcase
        {
            set
            {
                if (value == _showcase || cameraController == null) return;
                _showcase = value;
                cameraController.Showcase = value != ShowcaseView.None;
                var rig = game.Player != null ? game.Player.GetComponentInChildren<RiderRig>() : null;
                float facing = rig != null ? rig.FacingSign : 1f;
                // Caméra du côté vers lequel regarde le rider ; en personnalisation, il apparaît à gauche de la grille.
                if (value == ShowcaseView.Customize) cameraController.SetShowcaseFraming(new Vector3(2.6f * facing, 1.3f, 0.9f), 0.42f);
                else cameraController.SetShowcaseFraming(new Vector3(3.1f * facing, 1.35f, 1.2f), 0f);
            }
        }

        public void ApplySettings()
        {
            var p = Profile;
            var router = game != null && game.Player != null ? game.Player.InputRouter : null;
            if (router != null)
            {
                router.SteerSensitivity = p.Sensitivity;
                router.InvertFlip = p.InvertFlip;
            }
            if (cameraController != null) cameraController.DistanceScale = CameraScales[Mathf.Clamp(p.CameraView, 0, CameraScales.Length - 1)];
            GraphicsQuality.Apply(p.Quality);
        }

        public string[] QualityNames => GraphicsQuality.Labels;
        public int QualityLevel => GraphicsQuality.Current;
        public float Fps => _fps;
        public string Version => Application.version;
    }
}
