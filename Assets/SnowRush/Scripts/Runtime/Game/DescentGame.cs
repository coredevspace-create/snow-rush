using System;
using SnowRush.Level;
using SnowRush.Player;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Game
{
    public enum GamePhase
    {
        /// <summary>Menus : le rider attend au départ.</summary>
        Menu,
        Countdown,
        Running,
        /// <summary>Descente : ligne d'arrivée franchie. Sans fin : plus de vies. Résultats, puis rejouer ou menu.</summary>
        Finished,
    }

    /// <summary>
    /// Boucle de jeu des deux modes :
    /// <list type="bullet">
    /// <item><b>Descente</b> : menu → compte à rebours → descente (figures, combo, pièces, chutes, pause) → arrivée (bonus
    /// de temps, récompenses et records enregistrés dans le profil) → rejouer ou menu ;</item>
    /// <item><b>Sans fin</b> (<see cref="EndlessTrack"/>) : même déroulé sur une piste générée sans fin, de plus en plus
    /// rapide et chargée ; chaque mètre rapporte des points (× combo x1/x2/x3/x5/x10) ; trois vies, la partie s'arrête
    /// à la troisième chute.</item>
    /// </list>
    /// Une partie abandonnée garde les pièces ramassées. Les écrans sont dessinés par l'interface
    /// (<see cref="SnowRush.UI.GameUi"/>). Le mode choisi est gardé dans le profil.
    /// </summary>
    [DefaultExecutionOrder(-40)] // juste après PlayerController
    public sealed class DescentGame : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private SlopeTerrain slope;
        [SerializeField] private CoinField coins;

        [Header("Course")]
        [Tooltip("Distance de la ligne d'arrivée depuis le haut de la piste (m).")]
        [SerializeField] private float finishDistance = 1240f;
        [SerializeField] private float countdownSeconds = 3f;
        [Tooltip("Vitesse au départ (m/s).")]
        [SerializeField] private float startSpeed = 8f;

        [Header("Bonus de temps")]
        [Tooltip("Chaque seconde gagnée sous ce temps rapporte des points à l'arrivée.")]
        [SerializeField] private float parTime = 100f;
        [SerializeField] private int pointsPerSecondUnderPar = 30;

        [Header("Mode Sans fin")]
        [Tooltip("Piste du mode Sans fin. Vide : seul le mode Descente est proposé.")]
        [SerializeField] private EndlessTrack endless;
        [Tooltip("Objets de la Descente cachés pendant le mode Sans fin (sapins, rochers, décor, arrivée) : rien à dessiner ni à tester. " +
                 "Éviter la piste et les tremplins, qui recalculent leur maillage à chaque réactivation.")]
        [SerializeField] private GameObject[] descenteObjects;
        [Tooltip("Chutes permises : la partie s'arrête quand il n'y a plus de vie.")]
        [Range(1, 9)] [SerializeField] private int endlessLives = 3;
        [Tooltip("Temps (s) entre la dernière chute et l'écran de fin (le rider finit sa culbute).")]
        [SerializeField] private float gameOverDelay = 1.8f;
        [Tooltip("Au-delà de cet écart à l'axe de la piste (m), le rider est hors piste (la piste détaillée s'arrête à 100 m).")]
        [SerializeField] private float endlessOutOfBounds = 92f;

        public GamePhase Phase { get; private set; } = GamePhase.Menu;
        /// <summary>Mode joué (choisi au menu, gardé dans le profil).</summary>
        public GameMode Mode { get; private set; } = GameMode.Descente;
        /// <summary>Partie en pause (le temps du jeu est arrêté).</summary>
        public bool Paused { get; private set; }
        public ScoreTracker Score { get; } = new ScoreTracker();
        /// <summary>Temps de course (s), depuis le départ.</summary>
        public float RunTime { get; private set; }
        public float CountdownLeft { get; private set; }
        /// <summary>Temps passé dans la phase actuelle (s).</summary>
        public float PhaseTime { get; private set; }
        public int TimeBonus { get; private set; }
        /// <summary>Pièces posées sur la piste (Descente). Le mode Sans fin n'a pas de total : 0.</summary>
        public int CoinsTotal => Mode == GameMode.Descente && coins != null ? coins.Total : 0;
        /// <summary>
        /// Vitesse affichée (km/h). En l'air, seule l'avancée compte : la vitesse de chute d'un grand saut ne fait pas
        /// grimper le compteur.
        /// </summary>
        public float SpeedKmh
        {
            get
            {
                var sim = player != null ? player.Simulation : null;
                if (sim == null) return 0f;
                if (sim.Phase != SnowRush.Simulation.RiderPhase.Airborne) return sim.Speed * 3.6f;
                var v = sim.Velocity;
                return Mathf.Sqrt(v.X * v.X + v.Z * v.Z) * 3.6f;
            }
        }
        /// <summary>Plus grande vitesse de la partie en cours (km/h).</summary>
        public float MaxSpeedKmh { get; private set; }
        /// <summary>Distance parcourue depuis le départ (m). Sans fin : plus loin atteint (une réapparition ne la réduit pas).</summary>
        public float Distance => Mode == GameMode.Endless
            ? Mathf.Max(0f, _furthestZ - EndlessTrack.StartZ)
            : Mathf.Clamp(DistanceDown(), 0f, finishDistance);
        /// <summary>Distance de l'arrivée (m) ; 0 en mode Sans fin.</summary>
        public float FinishDistance => Mode == GameMode.Endless ? 0f : finishDistance;
        public PlayerController Player => player;
        /// <summary>Vrai si la scène contient la piste du mode Sans fin.</summary>
        public bool EndlessAvailable => endless != null;
        /// <summary>Vies restantes (mode Sans fin).</summary>
        public int Lives { get; private set; }
        /// <summary>Vies au départ (mode Sans fin ; 0 en Descente).</summary>
        public int MaxLives => Mode == GameMode.Endless ? endlessLives : 0;
        /// <summary>Niveau de difficulté atteint, 1 à 10 (mode Sans fin ; 0 en Descente).</summary>
        public int DifficultyLevel => Mode == GameMode.Endless && endless != null ? endless.Course.Level(_furthestZ) : 0;
        /// <summary>Vitesse plafond actuelle (km/h) : fixe en Descente, croissante en Sans fin.</summary>
        public float SpeedCapKmh => player != null && player.Simulation != null ? player.Simulation.SpeedCap * 3.6f : 0f;
        /// <summary>Bilan de la dernière partie terminée et ce qu'elle a rapporté.</summary>
        public RunReport LastReport { get; private set; }
        public RunRewards LastRewards { get; private set; }
        /// <summary>Pièces gardées de la dernière partie abandonnée.</summary>
        public int AbandonedCoins { get; set; }

        public event Action<TrickAward> TrickLanded;
        public event Action Crashed;

        private Vector3 _startPosition;
        private float _startHeading;
        private bool _tookOffSwitch;
        private float _defaultSpeedCap;
        private float _defaultKillHeight;
        private float _brakeCap;
        private bool _ready;
        private float _furthestZ = EndlessTrack.StartZ;
        private float _gameOverAt = -1f;
        private CoinField _endlessCoins;

        private void Start()
        {
            if (player == null || player.Simulation == null)
            {
                Debug.LogWarning("[SnowRush] DescentGame : aucun rider (PlayerController) référencé. " +
                                 "Relancez Snow Rush > Setup > 2. Générer la scène d'essai.", this);
                enabled = false;
                return;
            }

            _startPosition = player.transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
            _startHeading = forward.sqrMagnitude > 1e-4f ? Mathf.Atan2(forward.x, forward.z) : 0f;
            _defaultSpeedCap = player.Simulation.Config.MaxSpeed;
            _defaultKillHeight = player.KillHeight;

            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.Crashed += OnCrashed;
            if (coins != null) coins.Collected += OnCoin;
            _endlessCoins = endless != null ? endless.Coins : null;
            if (_endlessCoins != null && _endlessCoins != coins) _endlessCoins.Collected += OnCoin;
            else _endlessCoins = null;

            Mode = endless != null ? ProfileStore.Profile.SelectedMode : GameMode.Descente;
            _ready = true;
            if (coins != null) coins.EnsureBuilt(); // avant de cacher le décor de la Descente (pièces hors des obstacles)
            ApplyMode();
            EnterMenu();
        }

        private void OnDisable()
        {
            if (Paused) Time.timeScale = 1f;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            // Appel entrant, application en arrière-plan : la partie attend le joueur.
            if (pauseStatus) SetPaused(true);
        }

        private void OnDestroy()
        {
            if (!_ready) return;
            if (player != null)
            {
                player.Jumped -= OnJumped;
                player.Landed -= OnLanded;
                player.Crashed -= OnCrashed;
            }
            if (coins != null) coins.Collected -= OnCoin;
            if (_endlessCoins != null) _endlessCoins.Collected -= OnCoin;
        }

        private void Update()
        {
            if (!_ready) return;
            float dt = Time.deltaTime;
            PhaseTime += dt;
            if (Mode == GameMode.Endless) FollowEndless();

            switch (Phase)
            {
                case GamePhase.Countdown:
                    CountdownLeft -= dt;
                    if (CountdownLeft <= 0f) EnterRunning();
                    break;

                case GamePhase.Running:
                    RunTime += dt;
                    Score.Tick(dt, player.IsGrounded);
                    MaxSpeedKmh = Mathf.Max(MaxSpeedKmh, SpeedKmh);
                    if (Mode == GameMode.Endless) UpdateEndlessRun();
                    else if (DistanceDown() >= finishDistance) EnterFinished();
                    break;

                case GamePhase.Finished:
                    // Freinage progressif après la ligne (ou fin de la culbute), puis le rider s'arrête.
                    _brakeCap = Mathf.MoveTowards(_brakeCap, 0f, dt * 12f);
                    player.SetSpeedCap(_brakeCap);
                    if (PhaseTime > 4f && player.enabled) player.enabled = false;
                    break;
            }
        }

        // ------------------------------------------------------------------ Commandes de l'interface

        /// <summary>Lance une partie (depuis le menu, l'écran de fin ou la pause : recommencer).</summary>
        public void StartRun()
        {
            if (!_ready) return;
            AbandonRun();
            SetPaused(false);
            EnterCountdown();
        }

        /// <summary>Retour au menu (depuis l'écran de fin ou la pause).</summary>
        public void ReturnToMenu()
        {
            if (!_ready) return;
            AbandonRun();
            SetPaused(false);
            EnterMenu();
        }

        /// <summary>
        /// Choisit le mode (au menu seulement) : le rider est posé au départ de la piste du mode et le choix est gardé
        /// dans le profil. Renvoie faux si le mode n'est pas disponible dans cette scène.
        /// </summary>
        public bool SelectMode(GameMode mode)
        {
            if (!_ready) return false;
            if (mode == GameMode.Endless && endless == null) return false;
            if (mode == Mode) return true;
            if (Phase != GamePhase.Menu) return false;
            Mode = mode;
            ProfileStore.Profile.SelectedMode = mode;
            ProfileStore.Save();
            ApplyMode();
            HoldAtStart();
            return true;
        }

        /// <summary>Met la partie en pause (compte à rebours ou course) ou la reprend.</summary>
        public void SetPaused(bool paused)
        {
            if (paused && Phase != GamePhase.Running && Phase != GamePhase.Countdown) return;
            if (Paused == paused) return;
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (_ready) SetControls(!paused && Phase == GamePhase.Running);
        }

        /// <summary>Partie quittée avant la fin : les pièces ramassées et le score sont gardés dans le profil.</summary>
        private void AbandonRun()
        {
            if (Phase != GamePhase.Running) return;
            var report = BuildReport(false);
            if (report.Coins <= 0 && report.Score <= 0) return;
            ProfileStore.Profile.ApplyRun(report);
            ProfileStore.Save();
            AbandonedCoins = report.Coins;
        }

        private RunReport BuildReport(bool finished) => new RunReport
        {
            Mode = Mode,
            Finished = finished,
            Score = Score.Score,
            TimeBonus = TimeBonus,
            Time = RunTime,
            Coins = Score.Coins,
            CoinsTotal = CoinsTotal,
            MaxCombo = Score.PeakCombo,
            Tricks = Score.TrickCount,
            Crashes = Score.CrashCount,
            BestTrickPoints = Score.BestTrickPoints,
            BestTrickName = Score.BestTrickName,
            BestSpin = Score.BestSpin,
            BestFlips = Score.BestFlips,
            Backflips = Score.Backflips,
            Frontflips = Score.Frontflips,
            MaxSpeedKmh = MaxSpeedKmh,
            Distance = finished && Mode == GameMode.Descente ? finishDistance : Distance,
            DistancePoints = Score.DistancePoints,
        };

        // ------------------------------------------------------------------ Phases

        private void SetPhase(GamePhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        private void EnterMenu()
        {
            SetPhase(GamePhase.Menu);
            if (coins != null) coins.ResetAll();
            HoldAtStart();
        }

        private void EnterCountdown()
        {
            SetPhase(GamePhase.Countdown);
            CountdownLeft = countdownSeconds;
            Score.Reset();
            RunTime = 0f;
            TimeBonus = 0;
            MaxSpeedKmh = 0f;
            if (coins != null) coins.ResetAll();
            HoldAtStart();
        }

        private void EnterRunning()
        {
            SetPhase(GamePhase.Running);
            player.enabled = true;
            GetStart(out var position, out float heading);
            player.RestartAt(position, heading, startSpeed);
            SetControls(true);
        }

        private void EnterFinished()
        {
            SetPhase(GamePhase.Finished);
            _gameOverAt = -1f;
            if (Mode == GameMode.Descente)
                TimeBonus = Score.AddBonus(Mathf.RoundToInt(Mathf.Max(0f, parTime - RunTime) * pointsPerSecondUnderPar));
            LastReport = BuildReport(true);
            LastRewards = ProfileStore.Profile.ApplyRun(LastReport);
            ProfileStore.Save();

            SetControls(false);
            player.AutoRespawn = false;
            _brakeCap = Mathf.Max(player.Simulation.Speed, 1f);
        }

        /// <summary>Rider immobile au départ du mode, commandes coupées (menu, compte à rebours).</summary>
        private void HoldAtStart()
        {
            _furthestZ = EndlessTrack.StartZ;
            _gameOverAt = -1f;
            Lives = MaxLives;
            if (Mode == GameMode.Endless) endless.ResetRun(); // piste du départ construite avant d'y poser le rider
            GetStart(out var position, out float heading);
            player.SetSpeedCap(_defaultSpeedCap);
            player.AutoRespawn = true;
            player.Simulation.TrackHeading = heading;
            player.RestartAt(position, heading, 0f);
            player.enabled = false;
            SetControls(false);
        }

        private void GetStart(out Vector3 position, out float heading)
        {
            if (Mode == GameMode.Endless)
            {
                position = endless.StartPosition;
                heading = endless.StartHeading;
            }
            else
            {
                position = _startPosition;
                heading = _startHeading;
            }
        }

        /// <summary>Montre la piste du mode choisi et cache l'autre ; règle le combo et la limite d'altitude.</summary>
        private void ApplyMode()
        {
            bool endlessMode = Mode == GameMode.Endless;
            if (endless != null)
            {
                endless.Visible = endlessMode;
                endless.Streaming = endlessMode;
            }
            if (descenteObjects != null)
            {
                foreach (var go in descenteObjects)
                    if (go != null && go != gameObject) go.SetActive(!endlessMode);
            }
            Score.ComboLadder = endlessMode ? ScoreTracker.EndlessLadder : ScoreTracker.DescenteLadder;
            // La piste Sans fin descend sans limite : la sortie de piste est surveillée ici (UpdateEndlessRun).
            player.KillHeight = endlessMode ? float.NegativeInfinity : _defaultKillHeight;
        }

        private void SetControls(bool enabledControls)
        {
            if (player.InputRouter != null) player.InputRouter.InputEnabled = enabledControls;
        }

        private float DistanceDown()
        {
            if (player == null) return 0f;
            return slope != null
                ? slope.transform.InverseTransformPoint(player.transform.position).z
                : player.transform.position.z - _startPosition.z;
        }

        // ------------------------------------------------------------------ Mode Sans fin

        /// <summary>La piste se construit autour du rider et l'axe de la piste guide son cap (virages).</summary>
        private void FollowEndless()
        {
            float z = endless.LocalZ(player.transform.position);
            endless.FocusZ = z;
            player.Simulation.TrackHeading = endless.Course.Heading(z);
        }

        private void UpdateEndlessRun()
        {
            Vector3 p = player.transform.position;
            float x = endless.LocalX(p), z = endless.LocalZ(p);
            var course = endless.Course;
            // Vitesse plafond : 72 km/h au départ, jusqu'à 100 km/h avec la difficulté.
            player.SetSpeedCap(course.SpeedCapKmh(Mathf.Max(z, 0f)) / 3.6f);

            if (!player.IsCrashed)
            {
                // Points de distance : seulement au-delà du point le plus loin atteint (pas de points en repassant au
                // même endroit après une réapparition).
                if (z > _furthestZ)
                {
                    Score.OnDistance(z - _furthestZ);
                    _furthestZ = z;
                }
                bool outside = Mathf.Abs(x - course.CenterX(z)) > endlessOutOfBounds;
                bool underground = p.y < endless.SurfacePoint(x, z).y - 12f;
                if (outside || underground) player.Simulation.Crash(CrashReason.OutOfBounds);
            }

            if (_gameOverAt >= 0f && RunTime >= _gameOverAt) EnterFinished();
        }

        // ------------------------------------------------------------------ Événements du rider

        private void OnJumped(JumpInfo info) => _tookOffSwitch = player.Simulation.IsSwitch;

        private void OnLanded(LandingResult result)
        {
            if (Phase != GamePhase.Running) return;
            var award = Score.OnLanding(result, _tookOffSwitch);
            if (award.HasValue) TrickLanded?.Invoke(award.Value);
        }

        private void OnCrashed(CrashReason reason)
        {
            if (Phase != GamePhase.Running) return;
            Score.OnCrash();
            if (Mode == GameMode.Endless && _gameOverAt < 0f)
            {
                Lives = Mathf.Max(0, Lives - 1);
                if (Lives == 0)
                {
                    // Plus de vie : le rider reste à terre, puis l'écran de fin.
                    player.AutoRespawn = false;
                    _gameOverAt = RunTime + gameOverDelay;
                }
            }
            Crashed?.Invoke();
        }

        private void OnCoin()
        {
            if (Phase == GamePhase.Running) Score.OnCoin();
        }
    }
}
