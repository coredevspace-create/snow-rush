using System;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>Heure du décor : jour, crépuscule et nuit selon la date et l'heure du téléphone (Alpes, 46° N).</summary>
    public class DayCycleTests
    {
        private static float Night(int month, int day, int hour, int minute, bool dst)
            => DayCycle.NightAmount(TimeOfDayMode.Auto, new DateTime(2026, month, day, hour, minute, 0), dst);

        [Test]
        public void FixedModes_IgnoreTheClock()
        {
            var midnight = new DateTime(2026, 12, 8, 0, 30, 0);
            var noon = new DateTime(2026, 12, 8, 12, 0, 0);
            Assert.AreEqual(0f, DayCycle.NightAmount(TimeOfDayMode.Day, midnight, false));
            Assert.AreEqual(1f, DayCycle.NightAmount(TimeOfDayMode.Night, noon, false));
        }

        [Test]
        public void Winter_DayAtNoon_NightFromAboutHalfPastFive()
        {
            Assert.AreEqual(0f, Night(12, 21, 12, 0, false), 1e-4f);
            Assert.AreEqual(0f, Night(12, 21, 15, 30, false), 1e-4f);
            float dusk = Night(12, 21, 16, 55, false);
            Assert.That(dusk, Is.GreaterThan(0.1f).And.LessThan(0.9f), "crépuscule vers 17 h en décembre");
            Assert.AreEqual(1f, Night(12, 21, 18, 0, false), 1e-4f);
            Assert.AreEqual(1f, Night(12, 21, 6, 30, false), 1e-4f);
            Assert.AreEqual(0f, Night(12, 21, 9, 30, false), 1e-4f);
        }

        [Test]
        public void Summer_StillDayAtEightPm_NightAfterHalfPastTen()
        {
            Assert.AreEqual(0f, Night(6, 21, 20, 0, true), 1e-4f);
            float dusk = Night(6, 21, 21, 30, true);
            Assert.That(dusk, Is.GreaterThan(0.1f).And.LessThan(0.9f), "crépuscule vers 21 h 30 en juin (heure d'été)");
            Assert.AreEqual(1f, Night(6, 21, 22, 45, true), 1e-4f);
            Assert.AreEqual(1f, Night(6, 21, 2, 0, true), 1e-4f);
            Assert.That(Night(6, 21, 6, 15, true), Is.LessThan(0.2f), "jour levé vers 6 h en juin");
        }

        [Test]
        public void DaylightSaving_ShiftsTheEveningByAnHour()
        {
            // Même date, même hauteur du soleil : une heure plus tard à l'heure d'été.
            float standard = Night(9, 20, 19, 30, false);
            float summer = Night(9, 20, 20, 30, true);
            Assert.AreEqual(standard, summer, 1e-4f);
        }

        [Test]
        public void NightAmount_DecreasesSmoothlyWithTheSunHeight()
        {
            float previous = 1f;
            for (float e = -20f; e <= 20f; e += 0.25f)
            {
                float n = DayCycle.NightAmount(e);
                Assert.That(n, Is.InRange(0f, 1f));
                Assert.That(n, Is.LessThanOrEqualTo(previous + 1e-6f));
                Assert.That(previous - n, Is.LessThan(0.05f), "pas de saut");
                previous = n;
            }
            Assert.AreEqual(1f, DayCycle.NightAmount(DayCycle.NightElevation - 1f));
            Assert.AreEqual(0f, DayCycle.NightAmount(DayCycle.DayElevation + 1f));
        }

        [Test]
        public void SunElevation_PeaksAtSolarNoon()
        {
            float noon = DayCycle.SunElevation(355, DayCycle.SolarNoonStandard, false);
            Assert.AreEqual(90f - DayCycle.LatitudeDeg - 23.44f, noon, 0.5f, "midi au solstice d'hiver");
            Assert.That(DayCycle.SunElevation(355, DayCycle.SolarNoonStandard - 2f, false), Is.LessThan(noon));
            Assert.That(DayCycle.SunElevation(355, DayCycle.SolarNoonStandard + 2f, false), Is.LessThan(noon));
            float summer = DayCycle.SunElevation(172, DayCycle.SolarNoonStandard + 1f, true);
            Assert.AreEqual(90f - DayCycle.LatitudeDeg + 23.44f, summer, 0.5f, "midi au solstice d'été (heure d'été)");
        }

        [Test]
        public void Describe_NamesTheMoment()
        {
            Assert.AreEqual("jour", DayCycle.Describe(0f, false));
            Assert.AreEqual("nuit", DayCycle.Describe(1f, true));
            Assert.AreEqual("crépuscule", DayCycle.Describe(0.5f, false));
            Assert.AreEqual("aube", DayCycle.Describe(0.5f, true));
        }
    }
}
