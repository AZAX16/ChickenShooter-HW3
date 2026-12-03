using UnityEngine;

namespace ChickenShooter
{
    public enum ActorRole { Laser, Egg, Chicken, Asteroid, Boss, Food, Gift }

    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
    public sealed class Actor : MonoBehaviour
    {
        [SerializeField] private ActorRole role;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Sprite[] flightFrames;
        [SerializeField, Min(.02f)] private float flightFrameSeconds = .105f;
        [SerializeField] private SpriteRenderer callMarker;
        [SerializeField] private Color warningColor = new(.98f,.72f,.26f);
        [SerializeField, Range(0f,1f)] private float idleMarkerOpacity = .42f;
        public ActorRole Role => role;
        public Actor Template { get; private set; }
        public bool Live { get; private set; }
        public int HP { get; private set; }
        public int MaxHP { get; private set; }
        public int Damage { get; private set; }
        public Vector2 Position => body.position;
        internal Vector2 Velocity;
        internal Vector2 Slot { get; set; }
        internal bool Diver { get; set; }
        internal bool Diving { get; set; }
        public bool ReturnAfterDive { get; internal set; }
        public bool Sweeping { get; internal set; }
        internal Vector2 SweepTarget { get; set; }
        internal float Progress { get; set; }
        internal float FireTimer { get; set; }
        internal Vector2[] Waypoints { get; set; }
        public BossBrain Boss => GetComponent<BossBrain>();
        ActorPool pool;
        StageDirector stage;
        float flash, flightAge;
        int frameIndex;
        MaterialPropertyBlock spriteProperties;
        static readonly int WhiteFlashId = Shader.PropertyToID("_WhiteFlash");

        public void Prepare(ActorPool owner, StageDirector director, Actor template,
            Vector2 position, Vector2 velocity, int hp, int damage)
        {
            pool = owner; stage = director; Template = template; HP = MaxHP = hp; Damage = damage;
            body.position = position; transform.position = position; Velocity = velocity;
            Slot = SweepTarget = default; Diver = Diving = ReturnAfterDive = Sweeping = false; Progress = FireTimer = flash = 0; Waypoints = null;
            SetCallWarning(false, 0f);
            flightAge = 0;
            frameIndex = 0;
            if (flightFrames != null && flightFrames.Length > 0) spriteRenderer.sprite = flightFrames[0];
            WhiteFlash(false);
            Live = true;
        }

        public void MarkReturned() => Live = false;
        public void Recycle() { if (Live) pool.Return(this); }
        public void StepTo(Vector2 position) => body.MovePosition(position);
        public void WarpTo(Vector2 position) { body.position = position; transform.position = position; }

        public void SetCallWarning(bool active, float progress)
        {
            spriteRenderer.color = Color.Lerp(normalColor, warningColor, active ? Mathf.Clamp01(progress) : 0);
            if (callMarker)
            {
                var tint = warningColor;
                tint.a = active ? 1f : idleMarkerOpacity;
                callMarker.color = tint;
                callMarker.enabled = active || idleMarkerOpacity > 0;
            }
        }

        public bool Hurt(int damage)
        {
            if (!Live || damage <= 0) return false;
            if (role != ActorRole.Chicken && role != ActorRole.Asteroid && role != ActorRole.Egg && role != ActorRole.Boss)
                return false;
            HP = Mathf.Max(0, HP - damage);
            if (HP == 0)
            {
                var location = Position;
                Recycle();
                stage.OnDestroyed(role, location);
            }
            else { flash = .09f; WhiteFlash(true); }
            return true;
        }

        void Update()
        {
            if (flightFrames != null && flightFrames.Length > 1)
            {
                flightAge += Time.deltaTime;
                if (flightAge >= flightFrameSeconds)
                {
                    int elapsedFrames = Mathf.FloorToInt(flightAge / flightFrameSeconds);
                    flightAge %= flightFrameSeconds;
                    frameIndex = (frameIndex + elapsedFrames) % flightFrames.Length;
                    spriteRenderer.sprite = flightFrames[frameIndex];
                }
            }
            if (flash <= 0) return;
            flash -= Time.deltaTime;
            if (flash <= 0) WhiteFlash(false);
        }

        void WhiteFlash(bool enabled)
        {
            spriteProperties ??= new MaterialPropertyBlock();
            spriteRenderer.GetPropertyBlock(spriteProperties);
            spriteProperties.SetFloat(WhiteFlashId, enabled ? 1f : 0f);
            spriteRenderer.SetPropertyBlock(spriteProperties);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!Live || !stage.AcceptsContacts) return;
            if (role == ActorRole.Laser)
            {
                var target = other.GetComponent<Actor>();
                if (!target || !target.Live || !target.Hurt(Damage)) return;
                Recycle();
            }
            else if (other.TryGetComponent<PlayerShip>(out var ship))
            {
                if (role == ActorRole.Food || role == ActorRole.Gift)
                { Recycle(); stage.Pickup(role, Position); }
                else if (stage.State == StageState.Playing && (role is ActorRole.Egg or ActorRole.Chicken or ActorRole.Asteroid or ActorRole.Boss))
                {
                    if (role == ActorRole.Egg) Recycle();
                    ship.ReceiveHit();
                }
            }
        }
    }
}
