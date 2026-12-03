using UnityEngine;

namespace ChickenShooter
{
    [CreateAssetMenu(menuName = "Chicken Shooter/Weapon")]
    public sealed class WeaponDataSO : ScriptableObject
    {
        public string displayName;
        public Sprite icon;
        public Actor shotPrefab;
        [Min(1)] public int damage = 1;
        [Min(.1f)] public float speed = 13f;
        [Min(.05f)] public float interval = .19f;
        public Vector2[] offsets;
        public float[] angles;
    }
}
