using UnityEngine;

namespace ChickenShooter
{
    public sealed class ParallaxStarfield : MonoBehaviour
    {
        [SerializeField] private Transform first;
        [SerializeField] private Transform second;
        [SerializeField, Min(1)] private float worldHeight = 12f;
        [SerializeField, Min(0)] private float unitsPerSecond = .2f;
        float travel;
        void Update()
        {
            travel = Mathf.Repeat(travel + unitsPerSecond * Time.deltaTime, worldHeight);
            var p = first.localPosition;
            first.localPosition = new Vector3(p.x, -travel, p.z);
            second.localPosition = new Vector3(p.x, worldHeight - travel, p.z);
        }
    }
}
