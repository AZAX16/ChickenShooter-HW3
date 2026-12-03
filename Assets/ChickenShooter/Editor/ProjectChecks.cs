using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ChickenShooter.Editor
{
    public static class ProjectChecks
    {
        [MenuItem("Chicken Shooter/02 - Validate Authored Project")]
        public static void Validate()
        {
            ProjectInputBackend.Validate();
            var campaign = CampaignProject.Read();
            var scenes = CampaignProject.ScenePaths(campaign);
            Require(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).SequenceEqual(scenes),
                "Build scene list does not match the Campaign. Run 08 - Sync Build Scene List From Campaign.");
            for (int i = 0; i < scenes.Length; i++)
            {
                var scene = EditorSceneManager.GetSceneByPath(scenes[i]);
                bool openedByCheck = !scene.IsValid() || !scene.isLoaded;
                if (openedByCheck) scene = EditorSceneManager.OpenScene(scenes[i], OpenSceneMode.Additive);
                try { ValidateScene(scene, campaign, i == 0 ? null : campaign.Levels[i - 1]); }
                finally { if (openedByCheck) EditorSceneManager.CloseScene(scene,true); }
            }
            Debug.Log($"Chicken Shooter structural checks passed for all {scenes.Length} scenes.");
        }

        static void ValidateScene(Scene scene, CampaignDataSO campaign, LevelDataSO level)
        {
            var roots = scene.GetRootGameObjects();
            var behaviours = roots.SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
            var events = Single<EventSystem>(behaviours, scene);
            var ui = Single<InputSystemUIInputModule>(behaviours, scene);
            Require(ui.gameObject == events.gameObject && ui.enabled && ui.actionsAsset && ui.point && ui.leftClick &&
                ui.scrollWheel && ui.move && ui.submit && ui.cancel, scene.name + " has incomplete New Input System UI wiring.");
            Require(!behaviours.OfType<StandaloneInputModule>().Any(),
                scene.name + " still contains a legacy StandaloneInputModule.");
            var manager = Single<GameManager>(behaviours, scene);
            Require(manager.CampaignDefinition == campaign, scene.name + " has the wrong Campaign asset.");
            Require(roots.SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0),
                scene.name + " has a GameObject with a missing script.");
            Require(behaviours.OfType<Button>().All(b => b.onClick.GetPersistentEventCount() > 0 &&
                b.onClick.GetPersistentTarget(0) && !string.IsNullOrEmpty(b.onClick.GetPersistentMethodName(0))),
                scene.name + " has an unwired Button.");
            if (!level)
            {
                CheckReferences(Single<MainMenuView>(behaviours,scene),"continueButton","music","effects","audioSource","status","mainActions","optionsActions","optionsButton","optionsBack");
                return;
            }
            var director = Single<StageDirector>(behaviours,scene);
            var so = CheckReferences(director, "level","pool","ship","input","worldCamera","weapons",
                "eggPrefab","foodPrefab","giftPrefab","hud","feedback");
            var pool = CheckReferences(Single<ActorPool>(behaviours,scene), "poolRoot","registeredPrefabs");
            CheckReferences(Single<ShooterInput>(behaviours,scene), "move","fire","bomb","pause","pointerPosition","pointerFire","pointerBomb");
            var ship = Single<PlayerShip>(behaviours, scene);
            var shipProps = CheckReferences(ship, "body", "view");
            ValidatePhysicsAndSprite(ship, shipProps, "view");
            CheckReferences(Single<StageFeedback>(behaviours,scene),"music","bossMusic","roosterCall","effects","shot","pickup","cluck","impact",
                "bomb","feathers","eggs","shockwave","cameraTransform");
            CheckReferences(Single<ShooterHud>(behaviours,scene),"levelRound","score","hearts","stock","food","powerText","powerPips","bossPanel",
                "bossLabel","bossHealth","pausePanel","lossPanel","victoryPanel","bannerPanel","banner","notification","flankLeft","flankRight");
            var data = (LevelDataSO)so.FindProperty("level").objectReferenceValue;
            Require(data == level && data.sceneName == scene.name && data.rounds is { Length: > 0 }
                && data.rounds.All(w => w && w.actorPrefab && w.count > 0) && data.bossPrefab && data.bossPrefab.GetComponent<BossBrain>() && data.music,
                scene.name + " has incomplete level data.");
            var prefabReferences = pool.FindProperty("registeredPrefabs");
            var registered = Enumerable.Range(0, prefabReferences.arraySize)
                .Select(i => (Actor)prefabReferences.GetArrayElementAtIndex(i).objectReferenceValue).ToHashSet();
            foreach (var actor in registered)
            {
                var actorProps = CheckReferences(actor, "body", "spriteRenderer");
                ValidatePhysicsAndSprite(actor, actorProps, "spriteRenderer");
            }
            Require(registered.Contains(data.bossPrefab) && data.rounds.All(w => registered.Contains(w.actorPrefab)),
                scene.name + " has a boss or wave prefab missing from the stage pool.");
            foreach (string field in new[] { "eggPrefab", "foodPrefab", "giftPrefab" })
                Require(registered.Contains((Actor)so.FindProperty(field).objectReferenceValue),
                    scene.name + " has a prefab missing from the pool: " + field);
            foreach (var wave in data.rounds.Where(w => w.roosterPrefab))
                Require(wave.roosterPrefab.Role == ActorRole.Chicken && registered.Contains(wave.roosterPrefab),
                    scene.name + " has a Rooster prefab missing from the stage pool.");
            var tiers = so.FindProperty("weapons");
            Require(tiers.arraySize == PlayerStats.MaxPower, scene.name + " requires six weapon tiers.");
            for (int i = 0; i < tiers.arraySize; i++)
            {
                var tier = (WeaponDataSO)tiers.GetArrayElementAtIndex(i).objectReferenceValue;
                Require(tier.shotPrefab && registered.Contains(tier.shotPrefab) && tier.icon &&
                    tier.angles.Length >= 1 && tier.offsets.Length == tier.angles.Length,
                    scene.name + " contains an invalid weapon tier.");
            }
        }

        static void ValidatePhysicsAndSprite(MonoBehaviour actor, SerializedObject properties, string spriteField)
        {
            var sprite = (SpriteRenderer)properties.FindProperty(spriteField).objectReferenceValue;
            Require(sprite.gameObject == actor.gameObject && sprite.sprite &&
                properties.FindProperty("body").objectReferenceValue == actor.GetComponent<Rigidbody2D>() &&
                actor.GetComponent<Collider2D>(), actor.name + " has incomplete 2D physics or sprite wiring.");
        }

        static T Single<T>(MonoBehaviour[] behaviours, Scene scene) where T : MonoBehaviour
        {
            var matches = behaviours.OfType<T>().ToArray();
            Require(matches.Length == 1, scene.name + ": expected one " + typeof(T).Name + ".");
            return matches[0];
        }

        static SerializedObject CheckReferences(MonoBehaviour behaviour, params string[] names)
        {
            var result = new SerializedObject(behaviour);
            foreach (string name in names)
            {
                var p = result.FindProperty(name);
                string marker = behaviour.GetType().Name + "." + name;
                Require(p != null, "Missing field " + marker);
                if (p.isArray)
                {
                    Require(p.arraySize > 0, "Empty array " + marker);
                    for (int i = 0; i < p.arraySize; i++)
                        Require(p.GetArrayElementAtIndex(i).objectReferenceValue != null, "Null asset " + marker + "[" + i + "]");
                }
                else Require(p.objectReferenceValue != null, "Unwired " + marker);
            }
            return result;
        }

        static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }

        [MenuItem("Chicken Shooter/03 - Build Windows x86_64")]
        public static void BuildWindows()
        {
            Validate();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Add Windows Build Support (Mono) to this Unity Editor through Unity Hub.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                throw new BuildFailedException("The Windows build expects the project's Mono scripting backend.");
            var path = Path.GetFullPath("Builds/Windows/ChickenShooter.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = CampaignProject.ScenePaths(CampaignProject.Read()),
                locationPathName = path, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows build {report.summary.result}, errors: {report.summary.totalErrors}");
            Debug.Log("Windows build completed: " + path);
        }
    }
}
