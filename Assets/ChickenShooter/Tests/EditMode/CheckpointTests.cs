using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ChickenShooter.Tests
{
    public sealed class CheckpointTests
    {
        const string CampaignPath = "Assets/ChickenShooter/Authored/Data/Campaign.asset";
        string directory;
        string path;
        CheckpointStore store;
        CampaignDataSO campaign;

        [SetUp] public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "ChickenShooter-" + Guid.NewGuid());
            path = Path.Combine(directory, "savegame.json");
            campaign = AssetDatabase.LoadAssetAtPath<CampaignDataSO>(CampaignPath);
            Assert.That(campaign, Is.Not.Null);
            store = new CheckpointStore(path, id => CampaignOrder.RoundCount(campaign.Levels, id));
        }
        [TearDown] public void CleanUp() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }

        LevelDataSO FindLevel(int id) => CampaignOrder.Find(campaign.Levels, id);

        [TestCase(1,5)]
        [TestCase(2,7)]
        [TestCase(3,10)]
        public void AuthoredRoundCounts(int level, int rounds) => Assert.That(FindLevel(level).rounds.Length, Is.EqualTo(rounds));

        [Test] public void ExtendedCampaignAssetsAcceptAnAddedWaveAndProgressToANonconsecutiveId()
        {
            string folder = "Assets/CheckpointTests-" + Guid.NewGuid().ToString("N");
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
            try
            {
                var third = UnityEngine.Object.Instantiate(FindLevel(3));
                var extraWave = UnityEngine.Object.Instantiate(third.rounds[^1]);
                AssetDatabase.CreateAsset(extraWave, folder + "/ExtraWave.asset");
                var extraRounds = new WaveDataSO[third.rounds.Length + 1];
                third.rounds.CopyTo(extraRounds, 0);
                extraRounds[^1] = extraWave;
                third.rounds = extraRounds;
                AssetDatabase.CreateAsset(third, folder + "/ThirdStage.asset");

                var fourth = UnityEngine.Object.Instantiate(FindLevel(1));
                fourth.stageNumber = 42;
                fourth.sceneName = "TestStage42";
                AssetDatabase.CreateAsset(fourth, folder + "/FourthStage.asset");

                var extended = ScriptableObject.CreateInstance<CampaignDataSO>();
                AssetDatabase.CreateAsset(extended, folder + "/TemporaryCampaign.asset");
                var serialized = new SerializedObject(extended);
                var ordered = serialized.FindProperty("levels");
                var levels = new[] { FindLevel(1), FindLevel(2), third, fourth };
                ordered.arraySize = levels.Length;
                for (int i = 0; i < levels.Length; i++)
                    ordered.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(extended);

                var extendedStore = new CheckpointStore(path, id => CampaignOrder.RoundCount(extended.Levels, id));
                var saved = new Checkpoint { level = 3, round = 11 };
                saved.stats.score = 4211;
                extendedStore.Write(saved);
                Assert.That(extendedStore.TryRead(out var restored), Is.True);
                Assert.That(restored.round, Is.EqualTo(11));
                Assert.That(store.TryRead(out _), Is.False);

                var next = CampaignOrder.After(extended.Levels, restored.level);
                Assert.That(next, Is.EqualTo(fourth));
                restored.EnterLevel(next.stageNumber);
                extendedStore.Write(restored);
                Assert.That(extendedStore.TryRead(out var fourthSave), Is.True);
                Assert.That((fourthSave.level, fourthSave.round, fourthSave.stats.score), Is.EqualTo((42, 1, 4211)));
                Assert.That(CampaignOrder.Find(extended.Levels, fourthSave.level).sceneName, Is.EqualTo("TestStage42"));
                Assert.That(CampaignOrder.After(extended.Levels, fourthSave.level), Is.Null);
            }
            finally { AssetDatabase.DeleteAsset(folder); }
        }

        [Test] public void RoundTripRetainsAllPlayerData()
        {
            var input = new Checkpoint { level = 2, round = 6 };
            input.stats.score = 2700; input.stats.lives = 2; input.stats.missiles = 5;
            input.stats.power = 3; input.stats.food = 75;
            store.Write(input);
            Assert.That(new CheckpointStore(path, id => CampaignOrder.RoundCount(campaign.Levels, id)).TryRead(out var restored), Is.True);
            Assert.That((restored.level, restored.round), Is.EqualTo((2,6)));
            Assert.That((restored.stats.score,restored.stats.lives,restored.stats.missiles,restored.stats.power,restored.stats.food),
                Is.EqualTo((2700,2,5,3,75)));
        }

        [Test] public void FatalRetryOverwritesCheckpointWithFreshLivesAtRoundOne()
        {
            var input = new Checkpoint();
            input.stats.score = 900; input.stats.power = 2;
            input.EnterLevel(2); input.round = 4; input.stats.score = 1400;
            store.Write(input);
            input.stats.lives = 0;
            input.RestartLevel(); store.Write(input);
            Assert.That(new CheckpointStore(path, id => CampaignOrder.RoundCount(campaign.Levels, id)).TryRead(out var restored), Is.True);
            Assert.That((restored.level,restored.round,restored.stats.lives,restored.stats.score,restored.stats.power),
                Is.EqualTo((2,1,3,900,2)));
            Assert.That(File.Exists(path + ".tmp"), Is.False);
        }

        [Test] public void NewStagePreservesAllCounters()
        {
            var input = new Checkpoint();
            input.stats.lives = 2; input.stats.food = 50; input.stats.score = 1350; input.stats.missiles = 4;
            input.EnterLevel(3);
            Assert.That((input.level,input.round,input.stats.lives,input.stats.food,input.stats.score,input.stats.missiles),
                Is.EqualTo((3,1,2,50,1350,4)));
            input.stats.food = 75;
            Assert.That(input.levelEntry.food, Is.EqualTo(50));
        }

        [Test] public void FoodAwardsBombAndResetsAtThreshold()
        {
            var state = new Checkpoint();
            state.CollectFood(75); Assert.That((state.stats.food, state.stats.missiles), Is.EqualTo((75,2)));
            state.CollectFood(25); Assert.That((state.stats.food, state.stats.missiles), Is.EqualTo((0,3)));
        }

        [Test] public void VictoryRemovesContinueSave() { store.Write(new Checkpoint()); store.Clear(); Assert.That(store.TryRead(out _), Is.False); }

        [TestCase("{}")]
        [TestCase("broken JSON")]
        [TestCase("{\"version\":1,\"level\":{\"index\":2,\"round\":8},\"stats\":{},\"levelEntry\":{}}")]
        public void InvalidCheckpointDoesNotEnableContinue(string contents)
        {
            Directory.CreateDirectory(directory); File.WriteAllText(path, contents);
            Assert.That(store.TryRead(out _), Is.False);
        }
    }
}
