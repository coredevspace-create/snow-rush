using SnowRush.Audio;
using SnowRush.CameraSystem;
using SnowRush.Game;
using SnowRush.Level;
using SnowRush.Player;
using SnowRush.Simulation;
using SnowRush.Core;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>Moteur de rendu de l'interface.</summary>
    public enum UiRenderer
    {
        /// <summary>Canvas uGUI (normal) : maillages mis à jour seulement quand l'écran change.</summary>
        Ugui,
        /// <summary>Ancien rendu OnGUI, gardé en secours et pour comparer.</summary>
        Imgui,
    }

    /// <summary>
    /// Interface du jeu dans la scène. Sépare la logique et l'affichage :
    /// <list type="bullet">
    /// <item>logique : la partie (<see cref="DescentGame"/>), le profil et les règles (Simulation), exposés aux écrans par
    /// <see cref="IGameSession"/> (implémentée ici) ;</item>
    /// <item>affichage : les écrans (<see cref="FrontEnd"/>) décrivent l'image sur une <see cref="UiCanvas"/>, rendue par
    /// uGUI (<see cref="UguiCanvas"/>) ou, en secours, par l'IMGUI (<see cref="ImguiCanvas"/>).</item>
    /// </list>
    /// Relie aussi la caméra des menus, la planche et la tenue du rider.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class GameUi : MonoBehaviour, IGameSession
    {
        [Tooltip("Rendu de l'interface : uGUI (Canvas, recommandé) ou IMGUI (ancien rendu, secours). Modifiable en jeu pour comparer.")]
        [SerializeField] private UiRenderer uiRenderer = UiRenderer.Ugui;
        [SerializeField] private DescentGame game;
        [SerializeField] private RiderCameraController cameraController;
        [SerializeField] private BoardSkin boardSkin;
        [SerializeField] private RiderOutfit riderOutfit;
        [Tooltip("Cycle jour/nuit du décor (réglage Jour / nuit des paramètres). Vide : cherché dans la scène.")]
        [SerializeField] private DayNightCycle dayNight;

        private static readonly float[] CameraScales = { 1f, 0.8f, 1.28f };

        private readonly FrontEnd _frontEnd = new FrontEnd();
        private UguiCanvas _ugui;
        private ImguiCanvas _imgui;
        private ImguiHost _imguiHost;
        private UnityUiCanvas _canvas;
        private UiRenderer _activeRenderer;
        private int _trickSerial;
        private int _crashSerial;
        private TrickAward _lastTrick;
        private ShowcaseView _showcase = (ShowcaseView)(-1);
        private ShowcaseBackdrop _backdrop;
        private float _previewYawTarget, _previewYaw;
        private bool _previewYawApplied;
        private Transform _rigTransform;
        private Quaternion _rigBaseRotation = Quaternion.identity;
        private float _fps;
        private float _fpsTimer;
        private int _fpsFrames;
        private bool _subscribed;

        /// <summary>Rendu utilisé (modifiable en jeu : l'interface change de moteur à l'image suivante).</summary>
        public UiRenderer InterfaceRenderer
        {
            get => uiRenderer;
            set => uiRenderer = value;
        }

        private void Start()
        {
            if (game == null) game = FindAnyObjectByType<DescentGame>();
            if (cameraController == null) cameraController = FindAnyObjectByType<RiderCameraController>();
            if (dayNight == null) dayNight = FindAnyObjectByType<DayNightCycle>();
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
            // Rider visible la nuit (lumière qui le suit, contour, bandes réfléchissantes, lampe frontale).
            RiderLighting.EnsureFor(game.Player);
            game.TrickLanded += OnTrick;
            game.Crashed += OnCrash;
            _subscribed = true;
            GameAudio.EnsureFor(game); // scène générée avant les sons : ils sont ajoutés ici
            ApplySettings();
            PreviewBoard(null);
            PreviewLook(Profile.Look);
        }

        private void OnDestroy()
        {
            ReleaseRenderer();
            if (!_subscribed || game == null) return;
            game.TrickLanded -= OnTrick;
            game.Crashed -= OnCrash;
        }

        private void OnDisable()
        {
            // Pas d'interface figée à l'écran si le composant est coupé.
            ReleaseRenderer();
        }

        private void EnsureRenderer()
        {
            if (_canvas != null && _activeRenderer == uiRenderer) return;
            ReleaseRenderer();
            _activeRenderer = uiRenderer;
            if (uiRenderer == UiRenderer.Imgui)
            {
                _imgui = new ImguiCanvas();
                _imguiHost = gameObject.AddComponent<ImguiHost>();
                _imguiHost.Owner = this;
                _canvas = _imgui;
            }
            else
            {
                _ugui = new UguiCanvas(transform);
                _canvas = _ugui;
            }
        }

        private void ReleaseRenderer()
        {
            if (_ugui != null) _ugui.Dispose();
            if (_imguiHost != null) Destroy(_imguiHost);
            _ugui = null;
            _imgui = null;
            _imguiHost = null;
            _canvas = null;
        }

        private void OnTrick(TrickAward award)
        {
            _lastTrick = award;
            _trickSerial++;
        }

        private void OnCrash() => _crashSerial++;

        private void Update()
        {
            EnsureRenderer();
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

        private void LateUpdate()
        {
            // Rendu uGUI : les écrans décrivent l'image après la logique de jeu de l'image, puis les couches du Canvas
            // qui ont changé sont mises à jour (le Canvas dessine juste avant l'affichage).
            if (_ugui != null && _canvas == _ugui)
            {
                _ugui.BeginFrame();
                _frontEnd.Draw(_ugui, this);
                _ugui.EndFrame();
            }
            UpdatePreviewYaw();
        }

        /// <summary>Rendu IMGUI de secours, appelé par <see cref="ImguiHost"/> depuis OnGUI.</summary>
        internal void DrawImgui()
        {
            if (Event.current.type != EventType.Repaint || _imgui == null || _canvas != _imgui) return;
            _imgui.BeginDraw();
            _frontEnd.Draw(_imgui, this);
        }

        /// <summary>Appels de dessin de l'interface à la dernière image (rendu uGUI ; -1 avec l'IMGUI).</summary>
        public int UiDrawCalls => _ugui != null ? _ugui.DrawCalls : -1;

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

        public GameMode Mode => game.Mode;
        public bool SelectMode(GameMode mode) => game.SelectMode(mode);
        public MapId Map => game.Map.Id;
        public bool SelectMap(MapId map) => game.SelectMap(map);
        public bool MapPlayable(MapId map) => game.MapPlayable(MapCatalog.Get(map));
        public int Lives => game.Lives;
        public int MaxLives => game.MaxLives;
        public int DifficultyLevel => game.DifficultyLevel;
        public float SpeedCapKmh => game.SpeedCapKmh;
        public bool Paused => game.Paused;
        public float PhaseTime => game.PhaseTime;
        public float CountdownLeft => game.CountdownLeft;
        public float CountdownDuration => game.CountdownDuration;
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
            PreviewLook(Profile.Look);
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

        public void PreviewLook(RiderLook look)
        {
            if (riderOutfit != null) riderOutfit.Apply(string.IsNullOrEmpty(look.Rider) ? Profile.Look : look);
        }

        public float PreviewYaw
        {
            set => _previewYawTarget = value;
        }

        public Vector2 PreviewOrbit
        {
            set
            {
                if (cameraController != null) cameraController.SetShowcaseOrbit(value.x, value.y);
            }
        }

        /// <summary>
        /// Fait tourner le rider sur lui-même dans les menus (autour de la normale de la pente : la planche reste à plat).
        /// Retour en douceur de face en quittant l'écran ; jamais pendant une descente.
        /// </summary>
        private void UpdatePreviewYaw()
        {
            if (_rigTransform == null)
            {
                var rig = game.Player != null ? game.Player.GetComponentInChildren<RiderRig>() : null;
                if (rig == null) return;
                _rigTransform = rig.transform;
                _rigBaseRotation = _rigTransform.localRotation;
            }
            bool menu = Phase == SessionPhase.Menu;
            float target = menu ? _previewYawTarget : 0f;
            float next = menu ? Mathf.LerpAngle(_previewYaw, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime)) : 0f;
            if (Mathf.Abs(Mathf.DeltaAngle(next, target)) < 0.05f) next = target;
            if (_previewYawApplied && Mathf.Approximately(next, _previewYaw)) return;
            _previewYaw = next;
            _previewYawApplied = true;
            _rigTransform.localRotation = _rigBaseRotation * Quaternion.Euler(0f, _previewYaw, 0f);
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

        public string Backdrop
        {
            set
            {
                if (_backdrop == null)
                {
                    if (string.IsNullOrEmpty(value) || cameraController == null || game == null || game.Player == null) return;
                    var rig = game.Player.GetComponentInChildren<RiderRig>();
                    _backdrop = ShowcaseBackdrop.For(cameraController.GetComponent<Camera>(), rig);
                    if (_backdrop == null) return;
                }
                _backdrop.Show(value);
            }
        }

        public bool IsNight => dayNight != null && dayNight.IsNight;

        public int Today => DailyShop.DayNumber(System.DateTime.Now);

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
            if (dayNight != null) dayNight.Mode = p.DayNight;
            AudioListener.volume = p.SoundVolume;
        }

        public string DayMoment => dayNight != null ? dayNight.Moment : null;

        public string[] QualityNames => GraphicsQuality.Labels;
        public int QualityLevel => GraphicsQuality.Current;
        public float Fps => _fps;
        /// <summary>Version du jeu (lue une fois : Application.version crée un nouveau texte à chaque lecture).</summary>
        public string Version => _version ??= Application.version;
        private string _version;
    }
}
