using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChickenShooter
{
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] private CampaignDataSO campaignDefinition;
        // Migration source for v4.2 prefabs; no longer an Inspector authoring field.
        [SerializeField, HideInInspector] private LevelDataSO[] campaign;
        public CampaignDataSO CampaignDefinition => campaignDefinition;
        public IReadOnlyList<LevelDataSO> Levels => campaignDefinition
            ? campaignDefinition.Levels : campaign ?? Array.Empty<LevelDataSO>();
        public static GameManager Instance { get; private set; }
        public Checkpoint State { get; private set; }
        public event Action StatsChanged;
        public event Action<string> SaveFailed;
        CheckpointStore store;

        void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            string path = Path.Combine(Application.persistentDataPath, "savegame.json");
#if UNITY_EDITOR
            var testFile = Environment.GetEnvironmentVariable("CHICKEN_SHOOTER_TEST_SAVE");
            if (!string.IsNullOrEmpty(testFile)) path = testFile;
#endif
            store = new CheckpointStore(path, id => CampaignOrder.RoundCount(Levels,id));
            Time.timeScale = 1;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public bool HasSave => store != null && CampaignOrder.IsValid(Levels) && store.TryRead(out _);

        public void NewGame()
        {
            if (!CampaignOrder.IsValid(Levels))
            { Debug.LogError("Assign a valid campaign to GameManager.", this); return; }
            State = new Checkpoint { level = Levels[0].stageNumber };
            Save();
            LoadLevel(State.level);
        }

        public void Continue()
        {
            if (!CampaignOrder.IsValid(Levels) || !store.TryRead(out var saved)) return;
            State = saved;
            LoadLevel(saved.level);
        }

        public bool EnterScene(LevelDataSO level)
        {
            // A gameplay scene can also be opened directly in the editor.
            if (!level || !CampaignOrder.IsValid(Levels) || CampaignOrder.Find(Levels,level.stageNumber) != level)
            { Debug.LogError("The scene's Level Data is not assigned to this campaign.",this); return false; }
            if (State == null || State.level != level.stageNumber ||
                State.round < 1 || State.round > level.rounds.Length)
                State = new Checkpoint { level = level.stageNumber };
            return true;
        }

        public void Save()
        {
            try { store.Write(State); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            { SaveFailed?.Invoke("Checkpoint could not be written: " + e.Message); }
        }

        public bool HasNextLevel => State != null && CampaignOrder.After(Levels,State.level) != null;

        public void CheckpointNextLevel()
        {
            var next = CampaignOrder.After(Levels,State.level);
            if (!next) return;
            State.EnterLevel(next.stageNumber);
            Save();
        }

        public void LoadCheckpointScene() => LoadLevel(State.level);

        public void Victory()
        {
            try { store.Clear(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            { SaveFailed?.Invoke("Could not clear the previous checkpoint: " + e.Message); }
        }

        public void MainMenu() { Time.timeScale = 1; SceneManager.LoadScene(CampaignOrder.MenuSceneName); }
        public void NotifyStatsChanged() => StatsChanged?.Invoke();

        void LoadLevel(int level)
        {
            var destination = CampaignOrder.Find(Levels,level);
            if (!destination)
            { Debug.LogError($"No Level Data has stage number {level}.",this); return; }
            Time.timeScale = 1;
            SceneManager.LoadScene(destination.sceneName);
        }
    }
}
