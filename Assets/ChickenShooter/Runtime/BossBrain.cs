using UnityEngine;

namespace ChickenShooter
{
    public enum BossPhase { Arrival, Volley, Sweep, Enraged }
    [RequireComponent(typeof(Actor))]
    public sealed class BossBrain : MonoBehaviour
    {
        [SerializeField, Range(.1f, .9f)] private float rageThreshold = .30f;
        [SerializeField, Min(.1f)] private float volleyInterval = .88f;
        [SerializeField, Min(.1f)] private float sweepInterval = .66f;
        [SerializeField, Min(.1f)] private float rageInterval = .43f;
        [SerializeField, Min(1)] private int patternScale = 1;
        public BossPhase Phase { get; private set; }
        Actor actor;
        StageDirector stage;
        float phaseTime, fireTime, reinforcementTime;

        public void Initialize(Actor owner, StageDirector director)
        {
            actor = owner; stage = director; reinforcementTime = 0; Enter(BossPhase.Arrival);
        }

        void Enter(BossPhase phase) { Phase = phase; phaseTime = fireTime = 0; }

        public void Step(float dt)
        {
            if (!actor.Live) return;
            phaseTime += dt; fireTime -= dt; reinforcementTime -= dt;
            if (Phase != BossPhase.Arrival && Phase != BossPhase.Enraged && actor.HP <= actor.MaxHP * rageThreshold)
                Enter(BossPhase.Enraged);
            switch (Phase)
            {
                case BossPhase.Arrival:
                    actor.StepTo(Vector2.MoveTowards(actor.Position, new Vector2(0, 3), dt * 3.7f));
                    if (actor.Position.y <= 3.05f) Enter(BossPhase.Volley);
                    break;
                case BossPhase.Volley:
                    actor.StepTo(new Vector2(Mathf.Sin(phaseTime * .8f) * 2.1f, 3));
                    if (fireTime <= 0) { stage.EggFan(actor.Position, Vector2.down, 3 + patternScale * 2, 11f); fireTime = volleyInterval; }
                    if (phaseTime >= 5f) Enter(BossPhase.Sweep);
                    break;
                case BossPhase.Sweep:
                    actor.StepTo(new Vector2(Mathf.Sin(phaseTime * 1.2f) * 3.2f, 3 - Mathf.Sin(phaseTime * 1.4f) * .85f));
                    if (fireTime <= 0) { stage.EggFan(actor.Position, stage.PlayerPosition - actor.Position, 2 + patternScale, 14f); fireTime = sweepInterval; }
                    if (phaseTime >= 5f) Enter(BossPhase.Volley);
                    break;
                case BossPhase.Enraged:
                    actor.StepTo(new Vector2(Mathf.Sin(phaseTime * 1.6f) * 2.8f, 2.9f));
                    if (fireTime <= 0) { stage.EggFan(actor.Position, stage.PlayerPosition - actor.Position, 4 + patternScale, 12f); fireTime = rageInterval; }
                    if (reinforcementTime <= 0) { stage.SummonAdds(); reinforcementTime = 5f; }
                    break;
            }
        }
    }
}
