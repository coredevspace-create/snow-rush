using SnowRush.Game;
using SnowRush.Simulation;
using UnityEditor;
using UnityEngine;

namespace SnowRush.EditorTools
{
    /// <summary>
    /// Outils de test, dans l'éditeur seulement (absents du jeu) : remplir le profil local pour essayer les achats et
    /// les déblocages (planches, riders) sans jouer des dizaines de descentes. Utilisables avant ou pendant le Play.
    /// </summary>
    internal static class ProfileTestTools
    {
        [MenuItem("Snow Rush/Test/Ajouter 5 000 pièces au profil local", priority = 40)]
        private static void AddCoins()
        {
            var profile = ProfileStore.Profile;
            profile.Coins += 5000;
            ProfileStore.Save();
            Debug.Log($"[SnowRush] Test : {profile.Coins} pièces sur le profil local.");
        }

        [MenuItem("Snow Rush/Test/Passer au niveau 5 (profil local)", priority = 41)]
        private static void ReachLevel5()
        {
            var profile = ProfileStore.Profile;
            int xp = 0;
            for (int level = 1; level < 5; level++) xp += Levels.XpToNext(level);
            profile.Xp = Mathf.Max(profile.Xp, xp);
            ProfileStore.Save();
            Debug.Log($"[SnowRush] Test : profil local au niveau {profile.Level}.");
        }

        [MenuItem("Snow Rush/Test/Effacer la progression locale", priority = 42)]
        private static void ResetProgress()
        {
            if (!EditorUtility.DisplayDialog("Snow Rush", "Effacer les pièces, le niveau, les planches et les riders du profil local ? " +
                                                          "(les réglages sont gardés)", "Effacer", "Annuler"))
                return;
            ProfileStore.ResetProgress();
            Debug.Log("[SnowRush] Test : progression locale effacée.");
        }
    }
}
