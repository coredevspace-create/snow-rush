using System;
using System.Threading.Tasks;
using SnowRush.Game;
using SnowRush.Player;
using SnowRush.Simulation;
using SnowRush.UI;
using UnityEngine;

namespace SnowRush.Audio
{
    /// <summary>
    /// Sons du jeu, calculés au lancement par <see cref="SoundSynth"/> (aucun fichier audio, aucune licence tierce), en
    /// tâche de fond : ils sont prêts une fraction de seconde après l'ouverture de la scène.
    /// <list type="bullet">
    /// <item>boucles qui suivent le rider : glisse (vitesse, neige), carre (virage serré, dérapage, freinage), vent
    /// (vitesse, plus fort en l'air, léger dans les menus) ;</item>
    /// <item>sons brefs : saut, réception (plus lourde si elle est approximative), chute, pièce (de plus en plus aiguë
    /// quand les pièces s'enchaînent), figure, compte à rebours et départ, arrivée ou fin de partie, boutons ;</item>
    /// <item>sons des écrans (<see cref="UiCanvas.PlaySound"/>) : récompense, coffre, montée de niveau, record,
    /// « presque ! », compteur qui défile, passage d'un écran à l'autre.</item>
    /// </list>
    /// Sons en 2D (la caméra suit le rider). Volume général : réglage « Volume des sons » des paramètres
    /// (<see cref="AudioListener.volume"/>, appliqué par l'interface). En pause, tout se tait sauf les boutons.
    /// Volumes et réponse à la vitesse : dans l'inspecteur, modifiables en Play Mode.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class GameAudio : MonoBehaviour
    {
        [Tooltip("Partie suivie. Vide : cherchée dans la scène.")]
        [SerializeField] private DescentGame game;

        [Header("Volumes (0..1)")]
        [SerializeField, Range(0f, 1f)] private float glideVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float carveVolume = 0.4f;
        [SerializeField, Range(0f, 1f)] private float windVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float jumpVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] private float landVolume = 0.75f;
        [SerializeField, Range(0f, 1f)] private float crashVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float coinVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float trickVolume = 0.4f;
        [Tooltip("Souffle de chaque demi-tour en l'air (vrille ou flip), plus aigu quand le rider tourne vite.")]
        [SerializeField, Range(0f, 1f)] private float spinVolume = 0.4f;
        [SerializeField, Range(0f, 1f)] private float countdownVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float finishVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] private float clickVolume = 0.3f;
        [Tooltip("Sons des écrans : cadeau, coffre, montée de niveau, record, « presque ! », compteurs, nouveau niveau du " +
                 "mode Sans fin ; passage d'un écran à l'autre (plus doux).")]
        [SerializeField, Range(0f, 1f)] private float rewardVolume = 0.5f;

        [Header("Glisse et vent")]
        [Tooltip("Vitesse (m/s) où la glisse commence à s'entendre, et où elle est à plein volume.")]
        [SerializeField] private Vector2 glideSpeed = new Vector2(1f, 22f);
        [Tooltip("Hauteur de la glisse à basse et à pleine vitesse (1 = son d'origine).")]
        [SerializeField] private Vector2 glidePitch = new Vector2(0.8f, 1.15f);
        [Tooltip("Vitesse (m/s) où le vent commence à souffler, et où il est à plein volume.")]
        [SerializeField] private Vector2 windSpeed = new Vector2(6f, 28f);
        [Tooltip("Hauteur du vent à basse et à pleine vitesse.")]
        [SerializeField] private Vector2 windPitch = new Vector2(0.85f, 1.25f);
        [Tooltip("Vent léger à l'arrêt et dans les menus (part du volume du vent).")]
        [SerializeField, Range(0f, 1f)] private float windAmbient = 0.2f;
        [Tooltip("Vent en l'air : multiplié par cette valeur (la glisse et la carre se taisent).")]
        [SerializeField] private float windAirBoost = 1.35f;
        [Tooltip("Temps de réponse des boucles (s) : plus court = elles suivent la vitesse plus vite.")]
        [SerializeField] private float loopResponse = 0.08f;

        [Header("Pièces")]
        [Tooltip("Demi-tons ajoutés pour chaque pièce enchaînée.")]
        [SerializeField] private float coinStep = 1f;
        [Tooltip("Au plus (demi-tons au-dessus de la note de base).")]
        [SerializeField] private float coinMaxSemitones = 7f;
        [Tooltip("Délai sans pièce (s) après lequel la série repart de la note de base.")]
        [SerializeField] private float coinStreakWindow = 0.9f;

        /// <summary>Sons de la scène (un seul à la fois).</summary>
        public static GameAudio Instance { get; private set; }

        private const int OneShotVoices = 8;

        private Task<float[][]> _synthesis;
        private AudioClip[] _clips;
        private AudioSource _glide, _carve, _wind, _ui;
        private readonly AudioSource[] _oneShots = new AudioSource[OneShotVoices];
        private readonly float[] _oneShotStart = new float[OneShotVoices];
        private PlayerController _player;
        private bool _subscribed;
        private bool _paused;
        private GamePhase _phase;
        private int _countdownStep;
        private float _coinSemitones;
        private float _lastCoinTime = -100f;
        private int _airSwishes;
        private float _glideLevel, _carveLevel, _windLevel;

        /// <summary>Ajoute les sons à la partie si la scène n'en a pas (scène générée avant les sons).</summary>
        public static void EnsureFor(DescentGame game)
        {
            if (Instance != null || game == null) return;
            var go = new GameObject("GameAudio");
            go.AddComponent<GameAudio>().game = game;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (game == null) game = FindAnyObjectByType<DescentGame>();
            EnsureListener();
            _glide = CreateSource("Glisse", true, 64);
            _carve = CreateSource("Carre", true, 64);
            _wind = CreateSource("Vent", true, 80);
            for (int i = 0; i < OneShotVoices; i++) _oneShots[i] = CreateSource("Son " + (i + 1), false, 100);
            _ui = CreateSource("Boutons", false, 120);
            _ui.ignoreListenerPause = true; // les boutons du menu de pause s'entendent
            if (game != null) _phase = game.Phase;

            // Calcul des sons (une centaine de millisecondes sur ordinateur) hors du fil principal : pas d'à-coup.
            int rate = SoundSynth.SampleRate;
            _synthesis = Task.Run(() =>
            {
                var all = SoundSynth.All;
                var data = new float[all.Length][];
                for (int i = 0; i < all.Length; i++) data[(int)all[i]] = SoundSynth.Generate(all[i], rate);
                return data;
            });
        }

        private void OnDisable()
        {
            if (_paused) AudioListener.pause = false;
            _paused = false;
            Unsubscribe();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_clips == null) return;
            foreach (var clip in _clips)
                if (clip != null) Destroy(clip);
        }

        private void Update()
        {
            if (_clips == null)
            {
                if (_synthesis == null || !_synthesis.IsCompleted) return;
                if (!BuildClips()) return;
            }
            if (game == null) return;
            if (!_subscribed) Subscribe();

            if (game.Paused != _paused)
            {
                _paused = game.Paused;
                AudioListener.pause = _paused;
            }
            UpdatePhase();
            UpdateLoops(Time.unscaledDeltaTime);
        }

        // ------------------------------------------------------------------ Boucles

        private void UpdateLoops(float dt)
        {
            float speed = 0f, carve = 0f;
            bool grounded = false, airborne = false;
            var surface = SurfaceKind.Groomed;
            var sim = game.Player != null ? game.Player.Simulation : null;
            if (sim != null)
            {
                speed = sim.Speed;
                carve = sim.CarveIntensity;
                grounded = sim.Phase == RiderPhase.Grounded;
                airborne = sim.Phase == RiderPhase.Airborne;
                surface = sim.Surface;
            }

            // Neige : la poudreuse étouffe la glisse, la glace la rend plus aiguë et fait crisser la carre.
            float surfaceVolume = surface == SurfaceKind.Powder ? 0.75f : surface == SurfaceKind.Ice ? 1.1f : 1f;
            float surfacePitch = surface == SurfaceKind.Powder ? 0.85f : surface == SurfaceKind.Ice ? 1.15f : 1f;
            float carveSurface = surface == SurfaceKind.Ice ? 1.3f : surface == SurfaceKind.Powder ? 0.7f : 1f;

            float glide01 = Ramp(speed, glideSpeed);
            float glideTarget = grounded ? glideVolume * glide01 * surfaceVolume : 0f;
            float carveTarget = grounded ? carveVolume * carve * Mathf.Lerp(0.3f, 1f, Ramp(speed, new Vector2(3f, 18f))) * carveSurface : 0f;
            float wind01 = Mathf.Max(windAmbient, Ramp(speed, windSpeed));
            float windTarget = windVolume * wind01 * (airborne ? windAirBoost : 1f);

            float k = 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, loopResponse));
            _glideLevel += (glideTarget - _glideLevel) * k;
            _carveLevel += (carveTarget - _carveLevel) * k;
            _windLevel += (windTarget - _windLevel) * k * 0.5f; // le vent change plus lentement

            UpdateAirSwish(sim, airborne);
            SetLoop(_glide, _glideLevel, Mathf.Lerp(glidePitch.x, glidePitch.y, glide01) * surfacePitch);
            SetLoop(_carve, _carveLevel, Mathf.Lerp(0.9f, 1.1f, carve) * surfacePitch);
            SetLoop(_wind, _windLevel, Mathf.Lerp(windPitch.x, windPitch.y, Ramp(speed, windSpeed)));
        }

        /// <summary>
        /// Rotations en l'air : un souffle au milieu de chaque demi-tour (vrille et flip comptés ensemble : 90°, 270°…),
        /// plus aigu quand ça tourne vite. Un ollie sans rotation reste silencieux.
        /// </summary>
        private void UpdateAirSwish(SnowboardPhysics sim, bool airborne)
        {
            if (!airborne || sim == null)
            {
                _airSwishes = 0;
                return;
            }
            var air = sim.Air;
            float turned = Mathf.Abs(air.SpinAngle) + Mathf.Abs(air.FlipAngle);
            int swishes = Mathf.FloorToInt((turned + 90f) / 180f);
            if (swishes <= _airSwishes) return;
            _airSwishes = swishes;
            float rate = Mathf.Abs(air.SpinRate) + Mathf.Abs(air.FlipRate);
            Play(SoundId.AirSwish, spinVolume, Mathf.Lerp(0.9f, 1.15f, Mathf.InverseLerp(300f, 900f, rate)) * UnityEngine.Random.Range(0.97f, 1.03f));
        }

        private static void SetLoop(AudioSource source, float volume, float pitch)
        {
            source.volume = Mathf.Clamp01(volume);
            source.pitch = pitch;
        }

        /// <summary>0 sous <c>range.x</c>, 1 au-dessus de <c>range.y</c>, en douceur entre les deux.</summary>
        private static float Ramp(float value, Vector2 range)
            => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(range.x, range.y, value));

        // ------------------------------------------------------------------ Phases de la partie

        private void UpdatePhase()
        {
            var phase = game.Phase;
            bool changed = phase != _phase;
            if (phase == GamePhase.Countdown)
            {
                // Un bip par seconde : 3, 2, 1.
                int step = Mathf.CeilToInt(game.CountdownLeft);
                if (changed) _countdownStep = int.MaxValue;
                if (step >= 1 && step < _countdownStep) Play(SoundId.Countdown, countdownVolume);
                _countdownStep = step;
            }
            if (!changed) return;
            if (phase == GamePhase.Running && _phase == GamePhase.Countdown) Play(SoundId.Go, countdownVolume);
            if (phase == GamePhase.Finished)
                Play(game.Mode == GameMode.Endless ? SoundId.GameOver : SoundId.Finish, finishVolume);
            _phase = phase;
        }

        // ------------------------------------------------------------------ Événements

        private void Subscribe()
        {
            _player = game.Player;
            if (_player != null)
            {
                _player.Jumped += OnJumped;
                _player.Landed += OnLanded;
                _player.Crashed += OnCrashed;
            }
            game.TrickLanded += OnTrick;
            game.CoinCollected += OnCoin;
            UiCanvas.ButtonClicked += OnButton;
            UiCanvas.SoundRequested += OnUiSound;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            if (_player != null)
            {
                _player.Jumped -= OnJumped;
                _player.Landed -= OnLanded;
                _player.Crashed -= OnCrashed;
            }
            if (game != null)
            {
                game.TrickLanded -= OnTrick;
                game.CoinCollected -= OnCoin;
            }
            UiCanvas.ButtonClicked -= OnButton;
            UiCanvas.SoundRequested -= OnUiSound;
            _subscribed = false;
        }

        private void OnJumped(JumpInfo info)
        {
            // Le saut d'un tremplin, sans ollie, fait moins de bruit que la tape de la planche.
            Play(SoundId.Jump, jumpVolume * (info.IsOllie ? 1f : 0.6f), UnityEngine.Random.Range(0.95f, 1.06f));
        }

        private void OnLanded(LandingResult result)
        {
            if (result.Quality == LandingQuality.Crash) return; // la chute a son propre son
            // Petit saut : réception plus douce.
            float weight = Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.2f, 1.2f, result.AirTime));
            var id = result.Quality == LandingQuality.Sloppy ? SoundId.LandHard : SoundId.Land;
            Play(id, landVolume * weight, UnityEngine.Random.Range(0.94f, 1.05f));
        }

        private void OnCrashed(CrashReason reason) => Play(SoundId.Crash, crashVolume, UnityEngine.Random.Range(0.95f, 1.04f));

        private void OnTrick(TrickAward award)
        {
            // Un peu plus aigu à mesure que le combo grimpe.
            float semitones = Mathf.Min(Mathf.Max(0, award.Combo - 1), 8) * 0.75f;
            Play(SoundId.Trick, trickVolume, Mathf.Pow(2f, semitones / 12f));
        }

        private void OnCoin()
        {
            float now = Time.time;
            _coinSemitones = now - _lastCoinTime <= coinStreakWindow ? Mathf.Min(_coinSemitones + coinStep, coinMaxSemitones) : 0f;
            _lastCoinTime = now;
            Play(SoundId.Coin, coinVolume, Mathf.Pow(2f, _coinSemitones / 12f));
        }

        private void OnButton()
        {
            if (_clips == null || clickVolume <= 0f) return;
            _ui.PlayOneShot(_clips[(int)SoundId.Click], clickVolume);
        }

        private void OnUiSound(UiSound sound, float pitch)
        {
            var (id, volume) = sound switch
            {
                UiSound.Reward => (SoundId.Reward, 1f),
                UiSound.Tick => (SoundId.Tick, 0.35f),
                UiSound.ChestOpen => (SoundId.ChestOpen, 1f),
                UiSound.LevelUp => (SoundId.LevelUp, 1f),
                UiSound.Record => (SoundId.Record, 1f),
                UiSound.Swipe => (SoundId.Swipe, 0.35f),
                UiSound.SpeedUp => (SoundId.SpeedUp, 0.8f),
                _ => (SoundId.Almost, 0.7f),
            };
            Play(id, rewardVolume * volume, pitch);
        }

        // ------------------------------------------------------------------ Lecture

        /// <summary>Son bref sur une voix libre (à défaut, celle qui joue depuis le plus longtemps).</summary>
        private void Play(SoundId id, float volume, float pitch = 1f)
        {
            if (_clips == null || volume <= 0f) return;
            int voice = 0;
            for (int i = 0; i < OneShotVoices; i++)
            {
                if (!_oneShots[i].isPlaying)
                {
                    voice = i;
                    break;
                }
                if (_oneShotStart[i] < _oneShotStart[voice]) voice = i;
            }
            var source = _oneShots[voice];
            source.Stop();
            source.clip = _clips[(int)id];
            source.volume = Mathf.Clamp01(volume);
            source.pitch = pitch;
            source.Play();
            _oneShotStart[voice] = Time.unscaledTime;
        }

        private bool BuildClips()
        {
            float[][] data;
            try
            {
                data = _synthesis.Result;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SnowRush] GameAudio : les sons n'ont pas pu être calculés (" + e.GetBaseException().Message +
                                 "). Le jeu continue sans son.", this);
                enabled = false;
                return false;
            }
            _synthesis = null;
            _clips = new AudioClip[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                if (data[i] == null) continue;
                var clip = AudioClip.Create("SnowRush_" + (SoundId)i, data[i].Length, 1, SoundSynth.SampleRate, false);
                clip.SetData(data[i], 0);
                _clips[i] = clip;
            }
            StartLoop(_glide, SoundId.Glide);
            StartLoop(_carve, SoundId.Carve);
            StartLoop(_wind, SoundId.Wind);
            return true;
        }

        private void StartLoop(AudioSource source, SoundId id)
        {
            source.clip = _clips[(int)id];
            source.volume = 0f;
            source.Play();
        }

        private AudioSource CreateSource(string label, bool loop, int priority)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.bypassReverbZones = true;
            source.priority = priority;
            return source;
        }

        /// <summary>Sans écouteur dans la scène, rien ne s'entend : la caméra principale en reçoit un.</summary>
        private static void EnsureListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null) return;
            var cam = Camera.main;
            if (cam != null) cam.gameObject.AddComponent<AudioListener>();
        }
    }
}
