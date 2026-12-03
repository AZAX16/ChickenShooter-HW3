using UnityEngine;

namespace ChickenShooter
{
    public enum Formation { Grid, Chevron, Cluster }
    public enum RoundKind { Chickens, Asteroids }
    [System.Flags] public enum FlankSides { None = 0, Left = 1, Right = 2, Both = Left | Right }

    [CreateAssetMenu(menuName = "Chicken Shooter/Wave")]
    public sealed class WaveDataSO : ScriptableObject
    {
        public RoundKind kind;
        public Actor actorPrefab;
        [Min(1)] public int count = 12;
        [Min(.1f)] public float moveSpeed = 2.5f;
        [Min(.1f)] public float fireInterval = 2.5f;
        [Min(1)] public int health = 1;
        public Formation formation;
        [Tooltip("Curved entry control points, relative to the formation slot.")] public Vector2[] waypoints;
        [Range(0, 1)] public float diverFraction;

        [Header("Rooster call")]
        [Tooltip("Optional: replaces one chicken and can order a coordinated dive once per wave.")]
        public Actor roosterPrefab;
        [Min(1)] public int roosterHealth = 4;
        [Min(0)] public float roosterDelay = 2.2f;
        [Min(.25f)] public float roosterWindup = 2f;
        [Min(.1f)] public float roosterDiveSpeed = 5.4f;
        [Min(0)] public float roosterDiveSpread = .6f;

        [Header("Flank squad")]
        public FlankSides flankSides;
        [Min(1)] public int flankCountPerSide = 2;
        [Min(0)] public float flankDelay = 3.8f;
        [Min(.25f)] public float flankTelegraph = 1.4f;
        [Min(.1f)] public float flankSweepSpeed = 4.5f;
        [Min(.1f)] public float flankDiveSpeed = 5.2f;
        [Min(0)] public int flankCenterDivers = 1;

        [SerializeField, HideInInspector] bool tacticsPresetApplied;
        public bool TacticsPresetApplied => tacticsPresetApplied;
        public void MarkTacticsPresetApplied() => tacticsPresetApplied = true;
    }
}
