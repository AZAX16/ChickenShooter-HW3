using System;
using System.IO;
using UnityEngine;

namespace ChickenShooter
{
    [Serializable]
    public sealed class PlayerStats
    {
        public const int MaxPower = 6;
        public int score;
        public int lives = 3;
        public int missiles = 2;
        public int power = 1;
        public int food;

        public void UpgradePower() => power = Mathf.Min(MaxPower, power + 1);

        public PlayerStats Copy() => (PlayerStats)MemberwiseClone();
        public bool IsValid => score >= 0 && lives >= 1 && lives <= 3 &&
            missiles >= 0 && power >= 1 && power <= MaxPower && food >= 0 && food < 100;
    }

    [Serializable]
    public sealed class Checkpoint
    {
        public int version = 1;
        public int level = 1;
        public int round = 1;
        public PlayerStats stats = new();
        public PlayerStats levelEntry = new();

        public bool IsValid => version == 1 && level >= 1 && round >= 1 &&
            stats != null && stats.IsValid && levelEntry != null && levelEntry.IsValid;

        public void RestartLevel() { round = 1; stats = levelEntry.Copy(); stats.lives = 3; }
        public void EnterLevel(int next) { level = next; round = 1; levelEntry = stats.Copy(); }

        public void CollectFood(int amount)
        {
            if (amount <= 0) return;
            long total = (long)stats.food + amount;
            stats.missiles = (int)Math.Min(int.MaxValue, stats.missiles + total / 100);
            stats.food = (int)(total % 100);
        }

        public void Award(int amount) => stats.score = (int)Math.Clamp((long)stats.score + amount, 0L, int.MaxValue);
    }

    public sealed class CheckpointStore
    {
        readonly string path;
        readonly Func<int,int> roundCount;
        public CheckpointStore(string path, Func<int,int> roundCount = null)
        {
            this.path = path;
            this.roundCount = roundCount;
        }

        bool CanSave(Checkpoint state) => state != null && state.IsValid &&
            (roundCount == null || state.round <= roundCount(state.level));

        public bool TryRead(out Checkpoint result)
        {
            result = null;
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length > 65536) return false;
                // FromJson field initializers cannot prove the checkpoint envelope was supplied.
                var raw = JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
                if (raw?.version != 1 || raw.level == null || raw.stats == null || raw.levelEntry == null) return false;
                result = new Checkpoint { version = raw.version, level = raw.level.index, round = raw.level.round,
                    stats = raw.stats, levelEntry = raw.levelEntry };
                if (!CanSave(result)) { result = null; return false; }
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { return false; }
        }

        public void Write(Checkpoint state)
        {
            if (!CanSave(state)) throw new ArgumentException("Invalid checkpoint for this campaign.");
            var envelope = new Envelope { version = 1, level = new LevelPosition { index = state.level, round = state.round },
                stats = state.stats, levelEntry = state.levelEntry };
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(envelope, true));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        public void Clear()
        {
            File.Delete(path);
            File.Delete(path + ".tmp");
        }

        [Serializable] sealed class Envelope
        {
            public int version;
            public LevelPosition level;
            public PlayerStats stats;
            public PlayerStats levelEntry;
        }

        [Serializable] sealed class LevelPosition { public int index; public int round; }
    }
}
