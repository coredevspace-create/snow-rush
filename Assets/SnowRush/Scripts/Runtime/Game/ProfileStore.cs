using System;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Game
{
    /// <summary>
    /// Profil du joueur sur l'appareil (PlayerPrefs, JSON) : monnaies gagnées en jeu, niveau, planches, records,
    /// succès et réglages. Aucune donnée n'est envoyée en ligne ; les achats réels passeront par un serveur.
    /// </summary>
    public static class ProfileStore
    {
        private const string Key = "SnowRush.Profile";
        private const string LegacyBestScoreKey = "SnowRush.Descente.BestScore";
        private const string LegacyBestTimeKey = "SnowRush.Descente.BestTime";

        private static PlayerProfile _profile;

        /// <summary>Le profil a été enregistré (planche équipée, réglages...).</summary>
        public static event Action Saved;

        public static PlayerProfile Profile
        {
            get
            {
                if (_profile == null) Load();
                return _profile;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _profile = null;
            Saved = null;
        }

        public static void Load()
        {
            PlayerProfile loaded = null;
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    loaded = JsonUtility.FromJson<PlayerProfile>(json);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[SnowRush] Profil illisible, un nouveau profil est créé : " + e.Message);
                }
            }
            if (loaded == null)
            {
                loaded = new PlayerProfile
                {
                    // Records enregistrés par la première version jouable.
                    BestScore = PlayerPrefs.GetInt(LegacyBestScoreKey, 0),
                    BestTime = PlayerPrefs.GetFloat(LegacyBestTimeKey, 0f),
                };
            }
            loaded.Sanitize();
            _profile = loaded;
        }

        public static void Save()
        {
            if (_profile == null) return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(_profile));
            PlayerPrefs.Save();
            Saved?.Invoke();
        }

        /// <summary>Efface la progression (les réglages, le mode et la carte choisis sont gardés).</summary>
        public static void ResetProgress()
        {
            var old = Profile;
            _profile = new PlayerProfile
            {
                Quality = old.Quality,
                Sensitivity = old.Sensitivity,
                InvertFlip = old.InvertFlip,
                ShowFps = old.ShowFps,
                CameraView = old.CameraView,
                Mode = old.Mode,
                TimeOfDay = old.TimeOfDay,
                Map = old.Map,
                SoundLevel = old.SoundLevel,
            };
            PlayerPrefs.DeleteKey(LegacyBestScoreKey);
            PlayerPrefs.DeleteKey(LegacyBestTimeKey);
            Save();
        }
    }
}
