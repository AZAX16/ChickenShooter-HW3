using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChickenShooter
{
    [CreateAssetMenu(menuName = "Chicken Shooter/Campaign")]
    public sealed class CampaignDataSO : ScriptableObject
    {
        [Tooltip("Played in this order. Stage numbers are stable save IDs, not array positions.")]
        [SerializeField] private LevelDataSO[] levels = Array.Empty<LevelDataSO>();
        public IReadOnlyList<LevelDataSO> Levels => levels ?? Array.Empty<LevelDataSO>();
    }

    public static class CampaignOrder
    {
        public const string MenuSceneName = "MainMenu";
        public static LevelDataSO Find(IReadOnlyList<LevelDataSO> levels, int stageId)
        {
            foreach (var level in levels)
                if (level && level.stageNumber == stageId) return level;
            return null;
        }

        public static LevelDataSO After(IReadOnlyList<LevelDataSO> levels, int stageId)
        {
            for (int i=0;i<levels.Count-1;i++)
                if (levels[i] && levels[i].stageNumber == stageId) return levels[i+1];
            return null;
        }

        public static int RoundCount(IReadOnlyList<LevelDataSO> levels, int stageId) =>
            Find(levels,stageId)?.rounds?.Length ?? 0;

        public static bool IsValid(IReadOnlyList<LevelDataSO> levels)
        {
            if (levels.Count == 0) return false;
            var ids = new HashSet<int>();
            var scenes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var level in levels)
            {
                if (!level || level.stageNumber <= 0 || string.IsNullOrWhiteSpace(level.sceneName) ||
                    string.Equals(level.sceneName, MenuSceneName, StringComparison.Ordinal) ||
                    level.rounds == null || level.rounds.Length == 0 ||
                    !ids.Add(level.stageNumber) || !scenes.Add(level.sceneName)) return false;
                foreach (var wave in level.rounds) if (!wave) return false;
            }
            return true;
        }
    }
}
