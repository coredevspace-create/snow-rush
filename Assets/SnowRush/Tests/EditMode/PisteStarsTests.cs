using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>Étoiles des pistes : arrivée, chrono sous le temps de référence, sans chute ; gagnées une fois pour toutes.</summary>
    public class PisteStarsTests
    {
        private static RunReport Descente(MapId map, float time, int crashes = 0, bool finished = true, float par = 0f)
            => new RunReport
            {
                Mode = GameMode.Descente, Map = map, Finished = finished, Time = time, Crashes = crashes, ParTime = par,
                Score = 3000, Distance = 900f,
            };

        [Test]
        public void Earned_CountsFinish_Chrono_AndNoCrash_Separately()
        {
            float par = MapCatalog.Get(MapId.Marmottes).ParTime;
            Assert.AreEqual(PisteStars.All, PisteStars.Earned(Descente(MapId.Marmottes, par - 1f)));
            Assert.AreEqual(PisteStars.Finish | PisteStars.NoCrash, PisteStars.Earned(Descente(MapId.Marmottes, par + 1f)),
                            "trop lent : pas d'étoile CHRONO");
            Assert.AreEqual(PisteStars.Finish | PisteStars.UnderPar, PisteStars.Earned(Descente(MapId.Marmottes, par - 1f, crashes: 2)),
                            "une chute : pas d'étoile SANS CHUTE, le chrono compte quand même");
            Assert.AreEqual(0, PisteStars.Earned(Descente(MapId.Marmottes, 30f, finished: false)), "sans arrivée, aucune étoile");

            var endless = Descente(MapId.Marmottes, 30f);
            endless.Mode = GameMode.Endless;
            Assert.AreEqual(0, PisteStars.Earned(endless), "le mode Sans fin ne donne pas d'étoiles");

            // Le temps de référence donné par le jeu passe avant celui de la carte.
            Assert.AreEqual(PisteStars.Finish | PisteStars.NoCrash, PisteStars.Earned(Descente(MapId.Marmottes, 60f, par: 50f)));
            Assert.AreEqual(PisteStars.All, PisteStars.Earned(Descente(MapId.Marmottes, 60f, par: 70f)));
        }

        [Test]
        public void Count_And_MaxTotal()
        {
            Assert.AreEqual(0, PisteStars.Count(0));
            Assert.AreEqual(1, PisteStars.Count(PisteStars.UnderPar));
            Assert.AreEqual(2, PisteStars.Count(PisteStars.Finish | PisteStars.NoCrash));
            Assert.AreEqual(3, PisteStars.Count(PisteStars.All));
            Assert.AreEqual(3, PisteStars.Count(0xFF), "bits inconnus ignorés");

            int playable = 0;
            foreach (var map in MapCatalog.All)
                if (map.Available) playable++;
            Assert.AreEqual(playable * 3, PisteStars.MaxTotal);
            Assert.GreaterOrEqual(PisteStars.MaxTotal, 15, "le succès des 15 étoiles est atteignable");
        }

        [Test]
        public void ApplyRun_AddsStars_GivesGemsOnlyOnce_AndNeverLosesThem()
        {
            var profile = new PlayerProfile();
            float par = MapCatalog.Get(MapId.LeMur).ParTime;

            // Première arrivée, lente et avec une chute : l'étoile ARRIVÉE.
            var first = profile.ApplyRun(Descente(MapId.LeMur, par + 20f, crashes: 1));
            Assert.AreEqual(PisteStars.Finish, first.Stars);
            Assert.AreEqual(PisteStars.Finish, first.NewStars);
            Assert.AreEqual(PisteStars.GemsPerStar, first.StarGems);
            Assert.AreEqual(PisteStars.Finish, profile.StarsFor(MapId.LeMur));

            // Rapide et sans chute : les deux autres, avec leurs gemmes.
            int gems = profile.Gems;
            var second = profile.ApplyRun(Descente(MapId.LeMur, par - 5f));
            Assert.AreEqual(PisteStars.All, second.Stars);
            Assert.AreEqual(PisteStars.UnderPar | PisteStars.NoCrash, second.NewStars);
            Assert.AreEqual(2 * PisteStars.GemsPerStar, second.StarGems);
            Assert.GreaterOrEqual(profile.Gems - gems, second.StarGems, "les gemmes des étoiles sont créditées");
            Assert.AreEqual(3, profile.StarCount(MapId.LeMur));
            CollectionAssert.Contains(profile.UnlockedAchievements, "stars3");

            // Une moins bonne descente ne retire rien et ne redonne rien.
            var third = profile.ApplyRun(Descente(MapId.LeMur, par + 40f, crashes: 4));
            Assert.AreEqual(PisteStars.Finish, third.Stars);
            Assert.AreEqual(0, third.NewStars);
            Assert.AreEqual(0, third.StarGems);
            Assert.AreEqual(3, profile.StarCount(MapId.LeMur));

            // Une descente abandonnée non plus.
            var quit = profile.ApplyRun(Descente(MapId.LeMur, 20f, finished: false));
            Assert.AreEqual(0, quit.Stars);
            Assert.AreEqual(3, profile.StarCount(MapId.LeMur));

            // Le mode Sans fin sur la même carte ne touche pas aux étoiles.
            var endless = Descente(MapId.LeMur, 200f);
            endless.Mode = GameMode.Endless;
            Assert.AreEqual(0, profile.ApplyRun(endless).StarGems);
            Assert.AreEqual(3, profile.TotalStars);
        }

        [Test]
        public void Stars_AreKeptPerMap_IncludingAlpes()
        {
            var profile = new PlayerProfile();
            profile.ApplyRun(Descente(MapId.Alpes, MapCatalog.Get(MapId.Alpes).ParTime + 30f));
            profile.ApplyRun(Descente(MapId.Marmottes, 10f, crashes: 1));
            Assert.AreEqual(PisteStars.Finish | PisteStars.NoCrash, profile.StarsFor(MapId.Alpes));
            Assert.AreEqual(PisteStars.Finish | PisteStars.UnderPar, profile.StarsFor(MapId.Marmottes));
            Assert.AreEqual(0, profile.StarsFor(MapId.Foret));
            Assert.AreEqual(4, profile.TotalStars);
            Assert.AreEqual(2, profile.BestStarCount);
        }

        [Test]
        public void Sanitize_KeepsValidStars_AndDropsTheRest()
        {
            var profile = new PlayerProfile { AlpesStars = 0x7F };
            profile.MapRecords.Add(new MapRecord { Map = (int)MapId.Foret, Mode = (int)GameMode.Descente, Stars = 0x0D });
            profile.MapRecords.Add(new MapRecord { Map = (int)MapId.Foret, Mode = (int)GameMode.Endless, Stars = 3 });
            profile.Sanitize();
            Assert.AreEqual(PisteStars.All, profile.AlpesStars);
            Assert.AreEqual(PisteStars.Finish | PisteStars.NoCrash, profile.StarsFor(MapId.Foret));
            Assert.AreEqual(0, profile.MapRecords.Find(r => r.Mode == (int)GameMode.Endless).Stars, "pas d'étoiles en Sans fin");
            Assert.AreEqual(5, profile.TotalStars);
        }

        [Test]
        public void ParTimes_LeaveRoomForEveryRider()
        {
            // Le chrono se gagne en dessous du temps de référence, sans être un exploit : chaque carte en a un.
            foreach (var map in MapCatalog.All)
            {
                if (!map.Available) continue;
                Assert.Greater(map.ParTime, 30f, map.Name);
            }
        }
    }
}
