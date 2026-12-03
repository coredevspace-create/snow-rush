using UnityEngine;

namespace SnowRush.Core
{
    /// <summary>
    /// Réglages globaux appliqués au démarrage : fréquence d'images cible, mise en veille de l'écran.
    /// Un seul exemplaire par scène de jeu. Le choix 60/30 FPS sera exposé dans les paramètres (Phase 3).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        public enum FrameRateTarget { Fps30 = 30, Fps60 = 60 }

        [SerializeField] private FrameRateTarget targetFrameRate = FrameRateTarget.Fps60;
        [SerializeField] private bool preventScreenSleep = true;

        private void Awake()
        {
            // Sur mobile, vSyncCount doit être à 0 pour que targetFrameRate soit respecté.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = (int)targetFrameRate;
            if (preventScreenSleep) Screen.sleepTimeout = SleepTimeout.NeverSleep;
#if ENABLE_LEGACY_INPUT_MANAGER
            UnityEngine.Input.multiTouchEnabled = true;
#endif
        }

        public void SetFrameRate(FrameRateTarget target)
        {
            targetFrameRate = target;
            Application.targetFrameRate = (int)target;
        }
    }
}
