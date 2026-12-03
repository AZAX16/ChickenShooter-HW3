using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ChickenShooter.Tests
{
    public sealed class SceneIntegrationTests
    {
        string filename;
        string oldSavePath;
        CheckpointStore store;

        [SetUp] public void UseIsolatedFile()
        {
            filename = Path.Combine(Path.GetTempPath(), "ChickenShooter-" + Guid.NewGuid() + ".json");
            oldSavePath = Environment.GetEnvironmentVariable("CHICKEN_SHOOTER_TEST_SAVE");
            Environment.SetEnvironmentVariable("CHICKEN_SHOOTER_TEST_SAVE", filename);
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (GameManager.Instance) UnityEngine.Object.Destroy(GameManager.Instance.gameObject);
            Time.timeScale = 1;
            yield return null;
            Environment.SetEnvironmentVariable("CHICKEN_SHOOTER_TEST_SAVE", oldSavePath);
            store?.Clear();
            store = null;
        }

        IEnumerator OpenMenu()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            store = new CheckpointStore(filename, id => CampaignOrder.RoundCount(GameManager.Instance.Levels, id));
        }

        [UnityTest] public IEnumerator ContinueLoadsSavedWaveAndPauseReturnsToSameWave()
        {
            Assert.That(Application.CanStreamedLevelBeLoaded("MainMenu"), Is.True,
                "MainMenu must be enabled in the authored build scene list.");
            yield return OpenMenu();
            var save = new Checkpoint { level = 2, round = 4 };
            save.stats.lives = 2; save.stats.power = 3; save.stats.food = 75;
            store.Write(save);
            Assert.That(GameManager.Instance.HasSave, Is.True);
            GameManager.Instance.Continue();
            yield return null; yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level2"));
            var stage = UnityEngine.Object.FindAnyObjectByType<StageDirector>();
            Assert.That((stage.Manager.State.round,stage.Manager.State.stats.power), Is.EqualTo((4,3)));
            stage.Pause();
            Assert.That(stage.State, Is.EqualTo(StageState.Paused));
            Assert.That(Time.timeScale, Is.Zero);
            stage.Resume();
            Assert.That(stage.State, Is.EqualTo(StageState.Intro));
            Assert.That(stage.Manager.State.round, Is.EqualTo(4));
        }

        [UnityTest] public IEnumerator LastChickenStartsSalvageAndNextCheckpointIncludesFood()
        {
            yield return OpenMenu();
            GameManager.Instance.NewGame();
            yield return null; yield return null;
            var stage = UnityEngine.Object.FindAnyObjectByType<StageDirector>();
            var pool = UnityEngine.Object.FindAnyObjectByType<ActorPool>();
            int announcedRound = 0;
            stage.RoundChanged += () => announcedRound = stage.Manager.State.round;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (stage.State == StageState.Intro && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(stage.State, Is.EqualTo(StageState.Playing));

            var spawned = new System.Collections.Generic.List<Actor>(pool.Active);
            var first = spawned.Find(a => a.Role == ActorRole.Chicken);
            Assert.That(first, Is.Not.Null);
            Assert.That(first.HP, Is.GreaterThanOrEqualTo(3));
            first.Hurt(1);
            Assert.That(first.Live, Is.True);
            foreach (var actor in spawned)
                if (actor.Live && actor.Role == ActorRole.Chicken) actor.Hurt(actor.HP);

            deadline = Time.realtimeSinceStartup + 1f;
            while (stage.State == StageState.Playing && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(stage.State, Is.EqualTo(StageState.Salvage));
            Assert.That(stage.Manager.State.round, Is.EqualTo(1));
            Assert.That(stage.SalvageTimeLeft, Is.GreaterThan(0f));
            float beforePause = stage.SalvageTimeLeft;
            stage.Pause();
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(stage.SalvageTimeLeft, Is.EqualTo(beforePause).Within(.001f));
            stage.Resume();
            Assert.That(stage.State, Is.EqualTo(StageState.Salvage));
            var pickups = new System.Collections.Generic.List<Actor>(pool.Active);
            Assert.That(pickups.Exists(a => a.Role == ActorRole.Food), Is.True);
            Assert.That(pickups.TrueForAll(a => WaveTuning.IsSalvage(a.Role)), Is.True);
            bool ate = false;
            foreach (var actor in pickups)
            {
                if (!ate && actor.Role == ActorRole.Food) { stage.Pickup(actor.Role, actor.Position); ate = true; }
                actor.Recycle();
            }

            deadline = Time.realtimeSinceStartup + 4f;
            while (stage.Manager.State.round == 1 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(store.TryRead(out var next), Is.True);
            Assert.That((next.round,next.stats.food), Is.EqualTo((2,25)));
            Assert.That(announcedRound, Is.EqualTo(2));
        }

        [UnityTest] public IEnumerator KillingRoosterBeforeTheCrowCancelsTheGroupDive()
        {
            yield return OpenMenu();
            store.Write(new Checkpoint { level = 1, round = 2 });
            GameManager.Instance.Continue();
            yield return null; yield return null;
            var stage = UnityEngine.Object.FindAnyObjectByType<StageDirector>();
            var pool = UnityEngine.Object.FindAnyObjectByType<ActorPool>();
            float limit = Time.realtimeSinceStartup + 10f;
            while (!stage.IsRoosterWarning && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(stage.IsRoosterWarning,Is.True);
            var snapshot = new System.Collections.Generic.List<Actor>(pool.Active);
            var rooster = snapshot.Find(a => a.Live && a.Template.name == "Rooster");
            Assert.That(rooster,Is.Not.Null);
            rooster.Hurt(rooster.HP);
            yield return new WaitForSeconds(2.2f);
            Assert.That(stage.IsRoosterWarning,Is.False);
            Assert.That(new System.Collections.Generic.List<Actor>(pool.Active).Exists(a => a.ReturnAfterDive),Is.False);
        }

        [UnityTest] public IEnumerator FastClearStillTelegraphsTheScheduledLeftFlank()
        {
            yield return OpenMenu();
            store.Write(new Checkpoint { level = 1, round = 4 });
            GameManager.Instance.Continue();
            yield return null; yield return null;
            var stage = UnityEngine.Object.FindAnyObjectByType<StageDirector>();
            var pool = UnityEngine.Object.FindAnyObjectByType<ActorPool>();
            float limit = Time.realtimeSinceStartup + 5f;
            while (stage.State == StageState.Intro && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(stage.State,Is.EqualTo(StageState.Playing));
            foreach (var actor in new System.Collections.Generic.List<Actor>(pool.Active))
                if (actor.Role == ActorRole.Chicken) actor.Hurt(actor.HP);
            limit = Time.realtimeSinceStartup + 1f;
            while (stage.FlankWarning == FlankSides.None && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(stage.FlankWarning,Is.EqualTo(FlankSides.Left));
            Assert.That(stage.Manager.State.round,Is.EqualTo(4));
            limit = Time.realtimeSinceStartup + 3f;
            while (stage.FlankWarning != FlankSides.None && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(new System.Collections.Generic.List<Actor>(pool.Active).Exists(a => a.Sweeping),Is.True);
        }

        [UnityTest] public IEnumerator DeathSavesRoundOneBeforeRetryOrSceneExit()
        {
            yield return OpenMenu();
            var saved = new Checkpoint { level = 3, round = 4 };
            saved.stats.lives = 1;
            store.Write(saved);
            GameManager.Instance.Continue();
            yield return null; yield return null;
            var stage = UnityEngine.Object.FindAnyObjectByType<StageDirector>();
            float end = Time.realtimeSinceStartup + 5;
            while (stage.State == StageState.Intro && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(stage.State, Is.EqualTo(StageState.Playing));
            stage.PlayerHit();
            Assert.That(stage.State, Is.EqualTo(StageState.GameOver));
            Assert.That(store.TryRead(out var reset), Is.True);
            Assert.That((reset.level,reset.round,reset.stats.lives), Is.EqualTo((3,1,3)));
            stage.MainMenu();
            yield return null; yield return null;
            GameManager.Instance.Continue();
            yield return null; yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Level3"));
            Assert.That((GameManager.Instance.State.round,GameManager.Instance.State.stats.lives), Is.EqualTo((1,3)));
        }
    }
}
