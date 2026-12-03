using UnityEngine;

namespace ChickenShooter
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
    public sealed class PlayerShip : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer view;
        [SerializeField, Min(.1f)] private float speed = 6.5f;
        [SerializeField, Min(.1f)] private float mouseSpeed = 30f;
        [SerializeField, Min(.1f)] private float invincibility = 1.4f;
        [SerializeField] private Vector2 hitboxHalfSize = new(.29f, .31f);
        StageDirector stage;
        float grace;
        public Vector2 Position => body.position;

        public void Initialize(StageDirector director) => stage = director;
        public void ResetShip()
        {
            grace = 0; view.enabled = true; body.position = new Vector2(0, -3.5f); transform.position = body.position;
        }
        public void Step(Vector2 movement, Rect viewport, float dt, Vector2? mouseTarget = null)
        {
            grace = Mathf.Max(0, grace - dt);
            view.enabled = grace <= 0 || Mathf.FloorToInt(grace * 16f) % 2 == 0;
            var next = mouseTarget.HasValue
                ? Vector2.MoveTowards(body.position, ClampToViewport(mouseTarget.Value, viewport, hitboxHalfSize), mouseSpeed * dt)
                : body.position + Vector2.ClampMagnitude(movement, 1) * (speed * dt);
            next = ClampToViewport(next, viewport, hitboxHalfSize);
            body.MovePosition(next);
        }
        public static Vector2 ClampToViewport(Vector2 position, Rect viewport, Vector2 margin)
        {
            float x = Mathf.Min(margin.x, viewport.width * .5f);
            float y = Mathf.Min(margin.y, viewport.height * .5f);
            return new Vector2(Mathf.Clamp(position.x, viewport.xMin + x, viewport.xMax - x),
                Mathf.Clamp(position.y, viewport.yMin + y, viewport.yMax - y));
        }

        public void ReceiveHit()
        {
            if (grace > 0 || !stage.AcceptsContacts) return;
            grace = invincibility;
            stage.PlayerHit();
        }
    }
}
