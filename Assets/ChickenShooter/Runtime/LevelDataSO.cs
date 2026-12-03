using UnityEngine;

namespace ChickenShooter
{
    [CreateAssetMenu(menuName = "Chicken Shooter/Level")]
    public sealed class LevelDataSO : ScriptableObject
    {
        [Min(1)] public int stageNumber = 1;
        public string sceneName;
        public string theme;
        public Color skyColor;
        public AudioClip music;
        public WaveDataSO[] rounds;
        public Actor bossPrefab;
        [Min(1)] public int bossHealth = 100;
    }
}
