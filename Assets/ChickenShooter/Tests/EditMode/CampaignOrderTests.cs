using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChickenShooter.Tests
{
    public sealed class CampaignOrderTests
    {
        readonly List<Object> assets = new();
        LevelDataSO MakeLevel(int id, int count)
        {
            var level = ScriptableObject.CreateInstance<LevelDataSO>();
            var wave = ScriptableObject.CreateInstance<WaveDataSO>();
            assets.Add(level); assets.Add(wave);
            level.stageNumber = id;
            level.sceneName = $"TestStage_{id}";
            level.rounds = new WaveDataSO[count];
            for(int i=0;i<count;i++) level.rounds[i] = wave;
            return level;
        }

        [TearDown] public void Cleanup()
        {
            foreach (var item in assets) Object.DestroyImmediate(item);
            assets.Clear();
        }

        [Test] public void SceneOrderFollowsAssignedAssetsAndStableIds()
        {
            var levels = new[] { MakeLevel(10,2), MakeLevel(77,8), MakeLevel(12,1), MakeLevel(50,13) };
            Assert.That(CampaignOrder.IsValid(levels),Is.True);
            Assert.That(CampaignOrder.After(levels,10),Is.SameAs(levels[1]));
            Assert.That(CampaignOrder.After(levels,77),Is.SameAs(levels[2]));
            Assert.That(CampaignOrder.After(levels,12),Is.SameAs(levels[3]));
            Assert.That(CampaignOrder.After(levels,50),Is.Null);
            Assert.That(CampaignOrder.RoundCount(levels,50),Is.EqualTo(13));
            Assert.That(CampaignOrder.RoundCount(levels,3),Is.Zero);
        }

        [Test] public void EditingWavesChangesSaveEligibilityWithoutChangingTheSchema()
        {
            var level = MakeLevel(50,2);
            var levels = new[] {level};
            string filename = Path.Combine(Path.GetTempPath(),"ChickenShooter-campaign-" + Guid.NewGuid() + ".json");
            var store = new CheckpointStore(filename,id => CampaignOrder.RoundCount(levels,id));
            var input = new Checkpoint {level = 50,round = 3};
            input.stats.power = 6;
            try
            {
                Assert.Throws<ArgumentException>(() => store.Write(input));
                level.rounds = new[] {level.rounds[0],level.rounds[0],level.rounds[0]};
                store.Write(input);
                Assert.That(store.TryRead(out var checkpoint),Is.True);
                Assert.That((checkpoint.version,checkpoint.level,checkpoint.round,checkpoint.stats.power), Is.EqualTo((1,50,3,6)));
                level.rounds = new[] {level.rounds[0]};
                Assert.That(store.TryRead(out _),Is.False);
            }
            finally { store.Clear(); }
        }

        [Test] public void DuplicateIdsOrSceneNamesAreRejected()
        {
            var first = MakeLevel(10,1);
            var second = MakeLevel(10,1);
            Assert.That(CampaignOrder.IsValid(new[] { first,second }),Is.False);
            second.stageNumber = 11;
            Assert.That(CampaignOrder.IsValid(new[] { first,second }),Is.False);
        }
    }
}
