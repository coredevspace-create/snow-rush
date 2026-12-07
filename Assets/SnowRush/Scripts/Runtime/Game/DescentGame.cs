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
        /// <summary>Ligne d'arrivée franchie : résultats, puis rejouer ou revenir au menu.</summary>
        Finished,
    }

    /// <summary>
    /// Mode « Descente » : boucle de jeu complète sur la piste.
    /// Menu → compte à rebours → descente (figures, combo, pièces, chutes, pause) → arrivée (bonus de temps,
    /// récompenses et records enregistrés dans le profil) → rejouer ou menu. Une descente abandonnée garde les
    /// pièces ramassées. Les écrans sont dessinés par l'interface (<see cref="SnowRush.UI.GameUi"/>).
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

        public GamePhase Phase { get; private set; } = GamePhase.Menu;
        /// <summary>Partie en pause (le temps du jeu est arrêté).</summary>
        public bool Paused { get; private set; }
        public ScoreTracker Score { get; } = new ScoreTracker();
        /// <summary>Temps de course (s), depuis le départ.</summary>
        public float RunTime { get; private set; }
        public float CountdownLeft { get; private set; }
        /// <summary>Temps passé dans la phase actuelle (s).</summary>
        public float PhaseTime { get; private set; }
        public int TimeBonus { get; private set; }
        public int CoinsTotal => coins != null ? coins.Total : 0;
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
        /// <summary>Plus grande vitesse de la descente en cours (km/h).</summary>
        public float MaxSpeedKmh { get; private set; }
        /// <summary>Distance parcourue depuis le départ (m).</summary>
        public float Distance => Mathf.Clamp(DistanceDown(), 0f, finishDistance);
        public float FinishDistance => finishDistance;
        public PlayerController Player => player;
        /// <summary>Bilan de la dernière descente terminée et ce qu'elle a rapporté.</summary>
        public RunReport LastReport { get; private set; }
        public RunRewards LastRewards { get; private set; }
        /// <summary>Pièces gardées de la dernière descente abandonnée.</summary>
        public int AbandonedCoins { get; set; }

        public event Action<TrickAward> TrickLanded;
        public event Action Crashed;

        private Vector3 _startPosition;
        private float _startHeading;
        private bool _tookOffSwitch;
        private float _defaultSpeedCap;
        private float _brakeCap;
        private bool _ready;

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

            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.Crashed += OnCrashed;
            if (coins != null) coins.Collected += OnCoin;
            _ready = true;
            EnterMenu();
        }

        private void OnDisable()
        {
            if (Paused) Time.timeScale = 1f;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            // Appel entrant, application en arrière-plan : la descente attend le joueur.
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
        }

        private void Update()
        {
            if (!_ready) return;
            float dt = Time.deltaTime;
            PhaseTime += dt;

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
                    if (DistanceDown() >= finishDistance) EnterFinished();
                    break;

                case GamePhase.Finished:
                    // Freinage progressif après la ligne, puis le rider s'arrête.
                    _brakeCap = Mathf.MoveTowards(_brakeCap, 0f, dt * 12f);
                    player.SetSpeedCap(_brakeCap);
                    if (PhaseTime > 4f && player.enabled) player.enabled = false;
                    break;
            }
        }

        // ------------------------------------------------------------------ Commandes de l'interface

        /// <summary>Lance une descente (depuis le menu, l'écran de fin ou la pause : recommencer).</summary>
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

        /// <summary>Met la descente en pause (compte à rebours ou course) ou la reprend.</summary>
        public void SetPaused(bool paused)
        {
            if (paused && Phase != GamePhase.Running && Phase != GamePhase.Countdown) return;
            if (Paused == paused) return;
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (_ready) SetControls(!paused && Phase == GamePhase.Running);
        }

        /// <summary>Descente quittée avant l'arrivée : les pièces ramassées et le score sont gardés dans le profil.</summary>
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
            Distance = finished ? finishDistance : Distance,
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
            player.RestartAt(_startPosition, _startHeading, startSpeed);
            SetControls(true);
        }

        private void EnterFinished()
        {
            SetPhase(GamePhase.Finished);
            TimeBonus = Score.AddBonus(Mathf.RoundToInt(Mathf.Max(0f, parTime - RunTime) * pointsPerSecondUnderPar));
            LastReport = BuildReport(true);
            LastRewards = ProfileStore.Profile.ApplyRun(LastReport);
            ProfileStore.Save();

            SetControls(false);
            player.AutoRespawn = false;
            _brakeCap = Mathf.Max(player.Simulation.Speed, 1f);
        }

        /// <summary>Rider immobile au départ, commandes coupées (menu, compte à rebours).</summary>
        private void HoldAtStart()
        {
            player.SetSpeedCap(_defaultSpeedCap);
            player.AutoRespawn = true;
            player.RestartAt(_startPosition, _startHeading, 0f);
            player.enabled = false;
            SetControls(false);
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
            Crashed?.Invoke();
        }

        private void OnCoin()
        {
            if (Phase == GamePhase.Running) Score.OnCoin();
        }
    }
}
