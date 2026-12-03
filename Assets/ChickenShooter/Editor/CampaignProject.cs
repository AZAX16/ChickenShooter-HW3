using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChickenShooter.Editor
{
    internal static class CampaignProject
    {
        internal const string Root = "Assets/ChickenShooter";
        internal const string Authored = Root + "/Authored";
        internal const string CampaignPath = Authored + "/Data/Campaign.asset";

        internal static CampaignDataSO Read()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDataSO>(CampaignPath);
            if (!campaign || !CampaignOrder.IsValid(campaign.Levels))
                throw new InvalidOperationException("Assign valid, distinct stage IDs, scene names, and waves in the Campaign asset. If upgrading, run 07.");
            return campaign;
        }

        internal static CampaignDataSO Ensure(IReadOnlyList<LevelDataSO> original)
        {
            var existing = AssetDatabase.LoadAssetAtPath<CampaignDataSO>(CampaignPath);
            if (existing) return Read();
            if (!CampaignOrder.IsValid(original))
                throw new InvalidOperationException("The existing GameManager has no valid ordered campaign to migrate.");
            var asset = ScriptableObject.CreateInstance<CampaignDataSO>();
            var data = new SerializedObject(asset);
            var levels = data.FindProperty("levels");
            levels.arraySize = original.Count;
            for (int i = 0; i < original.Count; i++)
                levels.GetArrayElementAtIndex(i).objectReferenceValue = original[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset,CampaignPath);
            return asset;
        }

        [MenuItem("Chicken Shooter/07 - Apply Campaign and Stage Art Update")]
        internal static void Migrate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before migrating the campaign.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            const string path = Authored + "/Prefabs/GameManager.prefab";
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
                throw new InvalidOperationException("No authored GameManager found. Fresh projects should run 01 instead.");
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var manager = root.GetComponent<GameManager>();
                var campaign = Ensure(manager.Levels);
                var so = new SerializedObject(manager);
                so.FindProperty("campaignDefinition").objectReferenceValue = campaign;
                // The asset keeps the same level objects and exact order; no wave or Level Data is rewritten.
                so.FindProperty("campaign").arraySize = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            ProjectAuthor.ImportRevisedStageArt();
            AssetDatabase.SaveAssets();
            Debug.Log("Campaign asset assigned and shared stage art refreshed. Existing level and wave assets, HUD layout, and player saves were kept. Run 02 to validate.");
        }

        internal static string[] ScenePaths(CampaignDataSO campaign)
        {
            var paths = AssetDatabase.FindAssets("t:Scene",new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var names = new[] { CampaignOrder.MenuSceneName }.Concat(campaign.Levels.Select(level => level.sceneName));
            return names.Select(n =>
            {
                var matches = paths.Where(p => string.Equals(Path.GetFileNameWithoutExtension(p),n,StringComparison.Ordinal)).ToArray();
                if (matches.Length != 1)
                    throw new InvalidOperationException($"Expected one scene asset named {n}; found {matches.Length}.");
                return matches[0];
            }).ToArray();
        }

        [MenuItem("Chicken Shooter/08 - Sync Build Scene List From Campaign")]
        internal static void SyncBuildScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before syncing the build scene list.");
            EditorBuildSettings.scenes = ScenePaths(Read()).Select(p => new EditorBuildSettingsScene(p,true)).ToArray();
            Debug.Log("Updated the build scene list from the Campaign asset.");
        }
    }
}
