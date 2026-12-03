using NUnit.Framework;

namespace ChickenShooter.Tests
{
    public sealed class WaveTuningTests
    {
        [TestCase(1,1,3)]
        [TestCase(1,5,4)]
        [TestCase(2,1,5)]
        [TestCase(2,5,7)]
        [TestCase(3,10,11)]
        public void RegularChickenDefaultsScale(int stage,int round,int expected) =>
            Assert.That(WaveTuning.ChickenHealth(stage, round), Is.EqualTo(expected));

        [Test]
        public void TacticsAreIntroducedOneAtATimeAndCombinedLater()
        {
            Assert.That(WaveTuning.DefaultRooster(1,1),Is.False);
            Assert.That(WaveTuning.DefaultRooster(1,2),Is.True);
            Assert.That(WaveTuning.DefaultFlanks(1,2),Is.EqualTo(FlankSides.None));
            Assert.That(WaveTuning.DefaultFlanks(1,4),Is.EqualTo(FlankSides.Left));
            Assert.That(WaveTuning.DefaultRooster(3,10),Is.True);
            Assert.That(WaveTuning.DefaultFlanks(3,10),Is.EqualTo(FlankSides.Both));
        }

        [Test]
        public void PowerUpgradesKeepOldSavesValidAndStopAtSix()
        {
            var state = new Checkpoint();
            state.stats.power = 3;
            Assert.That(state.IsValid, Is.True);
            for (int i = 4; i <= PlayerStats.MaxPower; i++)
            {
                state.stats.UpgradePower();
                Assert.That(state.stats.power, Is.EqualTo(i));
                Assert.That(state.IsValid, Is.True);
            }
            state.stats.UpgradePower();
            Assert.That(state.stats.power, Is.EqualTo(6));
        }

        [TestCase(.15f,true,false)]
        [TestCase(4.9f,true,false)]
        [TestCase(5f,true,true)]
        [TestCase(.3f,false,false)]
        [TestCase(.9f,false,true)]
        public void LootGetsTimeWithoutMakingEmptyArenaWait(float time,bool loot,bool shouldAdvance) =>
            Assert.That(WaveTuning.SalvageFinished(time,.85f,5f,loot),Is.EqualTo(shouldAdvance));
    }
}
