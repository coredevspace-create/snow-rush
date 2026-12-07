using System;
using SnowRush.Controls;
using SnowRush.Level;
using SnowRush.Player;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Game
{
    public enum GamePhase
    {
        /// <summary>Écran titre : le rider attend au départ.</summary>
        Title,
        Countdown,
        Running,
        /// <summary>Ligne d'arrivée franchie : résultats, puis rejouer.</summary>
        Finished,
    }

    /// <summary>
    /// Mode « Descente » : première boucle de jeu complète sur la piste.
    /// Écran titre → compte à rebours → descente (figures, combo, pièces, chutes) → arrivée (bonus de temps,
    /// record enregistré sur l'appareil) → rejouer. La glisse et les commandes sont celles de la Phase 1.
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

        private const string BestScoreKey = "SnowRush.Descente.BestScore";
        private const string BestTimeKey = "SnowRush.Descente.BestTime";

        public GamePhase Phase { get; private set; } = GamePhase.Title;
        public ScoreTracker Score { get; } = new ScoreTracker();
        /// <summary>Temps de course (s), depuis le départ.</summary>
        public float RunTime { get; private set; }
        public float CountdownLeft { get; private set; }
        /// <summary>Temps passé dans la phase actuelle (s).</summary>
        public float PhaseTime { get; private set; }
        public int BestScore { get; private set; }
        public float BestTime { get; private set; }
        public bool NewRecord { get; private set; }
        public bool NewBestTime { get; private set; }
        public int TimeBonus { get; private set; }
        public int CoinsTotal => coins != null ? coins.Total : 0;
        public float SpeedKmh => player != null && player.Simulation != null ? player.Simulation.Speed * 3.6f : 0f;
        /// <summary>Avancement vers l'arrivée (0 → 1).</summary>
        public float Progress => Mathf.Clamp01(DistanceDown() / Mathf.Max(1f, finishDistance));
        public bool CanRestart => Phase == GamePhase.Finished && PhaseTime > 1.2f;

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
            BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
            BestTime = PlayerPrefs.GetFloat(BestTimeKey, 0f);

            player.Jumped += OnJumped;
            player.Landed += OnLanded;
            player.Crashed += OnCrashed;
            if (coins != null) coins.Collected += OnCoin;
            _ready = true;
            EnterTitle();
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
                case GamePhase.Title:
                    if (ScreenTap.PressedThisFrame()) EnterCountdown();
                    break;

                case GamePhase.Countdown:
                    CountdownLeft -= dt;
                    if (CountdownLeft <= 0f) EnterRunning();
                    break;

                case GamePhase.Running:
                    RunTime += dt;
                    Score.Tick(dt, player.IsGrounded);
                    if (DistanceDown() >= finishDistance) EnterFinished();
                    break;

                case GamePhase.Finished:
                    // Freinage progressif après la ligne, puis le rider s'arrête.
                    _brakeCap = Mathf.MoveTowards(_brakeCap, 0f, dt * 12f);
                    player.SetSpeedCap(_brakeCap);
                    if (PhaseTime > 4f && player.enabled) player.enabled = false;
                    if (CanRestart && ScreenTap.PressedThisFrame()) EnterCountdown();
                    break;
            }
        }

        // ------------------------------------------------------------------ Phases

        private void SetPhase(GamePhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
        }

        private void EnterTitle()
        {
            SetPhase(GamePhase.Title);
            HoldAtStart();
        }

        private void EnterCountdown()
        {
            SetPhase(GamePhase.Countdown);
            CountdownLeft = countdownSeconds;
            Score.Reset();
            RunTime = 0f;
            TimeBonus = 0;
            NewRecord = NewBestTime = false;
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
            NewRecord = Score.Score > BestScore;
            if (NewRecord)
            {
                BestScore = Score.Score;
                PlayerPrefs.SetInt(BestScoreKey, BestScore);
            }
            NewBestTime = BestTime <= 0f || RunTime < BestTime;
            if (NewBestTime)
            {
                BestTime = RunTime;
                PlayerPrefs.SetFloat(BestTimeKey, BestTime);
            }
            PlayerPrefs.Save();

            SetControls(false);
            player.AutoRespawn = false;
            _brakeCap = Mathf.Max(player.Simulation.Speed, 1f);
        }

        /// <summary>Rider immobile au départ, commandes coupées (écran titre, compte à rebours).</summary>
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
