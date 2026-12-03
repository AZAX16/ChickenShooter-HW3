using System;
using UnityEngine;

namespace ChickenShooter
{
    public enum StageState { Intro, Playing, Paused, Transition, GameOver, Victory, Salvage }
    [DisallowMultipleComponent]
    public sealed class StageDirector : MonoBehaviour
    {
        [SerializeField] private LevelDataSO level;
        [SerializeField] private ActorPool pool;
        [SerializeField] private PlayerShip ship;
        [SerializeField] private ShooterInput input;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private WeaponDataSO[] weapons;
        [SerializeField] private Actor eggPrefab;
        [SerializeField] private Actor foodPrefab;
        [SerializeField] private Actor giftPrefab;
        [SerializeField] private ShooterHud hud;
        [SerializeField] private StageFeedback feedback;
        [SerializeField, Range(.15f, .2f)] private float bossBombFraction = .18f;
        [SerializeField, Min(.1f)] private float introSeconds = 1.15f;
        [SerializeField, Min(.1f)] private float transitionSeconds = 1.5f;
        [Header("Between waves")]
        [SerializeField, Min(.2f)] private float salvageMinimum = .85f;
        [SerializeField, Min(1f)] private float salvageSeconds = 5f;
        [SerializeField, Min(.1f)] private float salvageRestHeight = .55f;
        [SerializeField, Min(.1f)] private float foodFallSpeed = 1.7f;
        [SerializeField, Min(.1f)] private float giftFallSpeed = 1.3f;
        public StageState State { get; private set; }
        public event Action RoundChanged;
        public event Action StateChanged;
        public event Action TacticalDisplayChanged;
        public bool AcceptsContacts => State is StageState.Playing or StageState.Salvage;
        public float SalvageTimeLeft => Mathf.Max(0f, SalvageDuration - salvageElapsed);
        public float SalvageFraction => SalvageTimeLeft / SalvageDuration;
        float SalvageDuration => Mathf.Max(salvageMinimum, salvageSeconds);
        public Vector2 PlayerPosition => ship.Position;
        public int BossHP => boss && boss.Live ? boss.HP : 0;
        public int BossMaxHP => boss && boss.Live ? boss.MaxHP : 0;
        public string BossPhaseName => boss && boss.Live ? boss.Boss.Phase.ToString() : "";
        public GameManager Manager { get; private set; }
        public bool IsRoosterWarning => State == StageState.Playing && !bossSpawned && callWinding &&
            !callResolved && rooster && rooster.Live;
        public float RoosterWarningFraction => IsRoosterWarning ? Mathf.Clamp01(1f - crowElapsed /
            Mathf.Max(.25f,wave.roosterWindup)) : 0;
        public FlankSides FlankWarning => State == StageState.Playing && !bossSpawned && flankWinding &&
            !flankResolved ? wave.flankSides : FlankSides.None;
        System.Random random;
        Actor boss, rooster;
        float waveElapsed, crowElapsed, flankElapsed;
        bool callWinding, callResolved, flankWinding, flankResolved;
        WaveDataSO wave;
        float timer, shotCooldown, diveTimer, salvageElapsed;
        bool bossSpawned, bossDefeated;
        int kills;
        Vector2 move;
        Vector2? mouseTarget;
        bool fire, bomb;

        void Start()
        {
            Manager = GameManager.Instance;
            if (!Manager || !level || !pool || !ship || !input || !worldCamera || !hud || !feedback || weapons == null || weapons.Length != PlayerStats.MaxPower)
            { Debug.LogError("Assign the StageDirector references in the Inspector.", this); enabled = false; return; }
            if (!Manager.EnterScene(level)) { enabled = false; return; }
            pool.Initialize();
            ship.Initialize(this);
            ship.ResetShip();
            hud.Initialize(this);
            BeginRound();
        }

        void BeginRound()
        {
            pool.Clear();
            feedback.PlayMusic(level.music);
            boss = rooster = null; bossSpawned = bossDefeated = false;
            callWinding = callResolved = flankWinding = false;
            waveElapsed = crowElapsed = flankElapsed = 0;
            shotCooldown = 0; diveTimer = 1.65f; kills = 0;
            move = default; mouseTarget = null; fire = bomb = false; input.Clear();
            wave = level.rounds[Manager.State.round - 1];
            flankResolved = wave.kind != RoundKind.Chickens || wave.flankSides == FlankSides.None || wave.flankCountPerSide <= 0;
            random = new System.Random(701 * level.stageNumber + 211 * Manager.State.round);
            SetState(StageState.Intro); timer = introSeconds;
            Manager.Save();
            RoundChanged?.Invoke();
        }

        void Update()
        {
            if (input.TakePause())
            {
                if (AcceptsContacts || State == StageState.Intro) Pause();
                else if (State == StageState.Paused) Resume();
                input.Clear();
                return;
            }

            if (AcceptsContacts) input.SamplePointer();
            bool bombPressed = input.TakeBomb();
            if (State == StageState.Intro || State == StageState.Transition)
            {
                timer -= Time.unscaledDeltaTime;
                if (timer > 0) return;
                if (State == StageState.Transition) { Manager.LoadCheckpointScene(); return; }
                SetState(StageState.Playing);
                SpawnWave();
            }

            if (AcceptsContacts)
            {
                bomb |= bombPressed;
                move = input.Movement;
                mouseTarget = input.SteeringWithMouse ? PointerToPlayfield(input.PointerPosition) : null;
                fire = input.Firing;
            }
        }

        void FixedUpdate()
        {
            if (!AcceptsContacts) return;
            float dt = Time.fixedDeltaTime;
            ship.Step(move, Bounds(), dt, mouseTarget);
            if (State == StageState.Salvage)
            {
                bomb = false;
                StepActors(dt);
                salvageElapsed += dt;
                TacticalDisplayChanged?.Invoke();
                if (WaveTuning.SalvageFinished(salvageElapsed, salvageMinimum, SalvageDuration, HasSalvage()))
                    AdvanceAfterSalvage();
                return;
            }

            shotCooldown -= dt;
            if (fire && shotCooldown <= 0) Shoot();
            if (bomb) { bomb = false; FireBomb(); }
            if (!bossSpawned && wave.kind == RoundKind.Chickens) StepTactics(dt);
            StepActors(dt);
            if (State != StageState.Playing) return;
            if (bossSpawned ? bossDefeated : flankResolved && !HasRoundTargets()) BeginSalvage();
        }

        void BeginSalvage()
        {
            salvageElapsed = 0;
            bomb = false;
            for (int i = pool.Active.Count - 1; i >= 0; i--)
                if (!WaveTuning.IsSalvage(pool.Active[i].Role)) pool.Active[i].Recycle();
            SetState(StageState.Salvage);
        }

        bool HasSalvage()
        {
            foreach (var actor in pool.Active)
                if (WaveTuning.IsSalvage(actor.Role)) return true;
            return false;
        }

        void AdvanceAfterSalvage()
        {
            pool.Clear();
            if (bossDefeated) { FinishStage(); return; }
            if (Manager.State.round == level.rounds.Length)
            {
                SetState(StageState.Playing);
                SpawnBoss();
                return;
            }
            Manager.State.round++;
            BeginRound(); // Commits the next-round checkpoint including newly collected loot.
        }

        Rect Bounds()
        {
            var y = worldCamera.orthographicSize;
            var x = y * worldCamera.aspect;
            return Rect.MinMaxRect(-x, -y, x, y);
        }

        Vector2 PointerToPlayfield(Vector2 screen)
        {
            var viewport = worldCamera.ScreenToViewportPoint(screen);
            var bounds = Bounds();
            // Map to the stationary playfield, not the camera's shake offset.
            return new Vector2(Mathf.Lerp(bounds.xMin, bounds.xMax, viewport.x),
                Mathf.Lerp(bounds.yMin, bounds.yMax, viewport.y));
        }

        void Shoot()
        {
            var weapon = weapons[Manager.State.stats.power - 1];
            shotCooldown = weapon.interval;
            for (int i = 0; i < weapon.angles.Length; i++)
            {
                Vector2 direction = Quaternion.Euler(0, 0, weapon.angles[i]) * Vector2.up;
                pool.Rent(weapon.shotPrefab, this, ship.Position + weapon.offsets[i], direction * weapon.speed, 1, weapon.damage);
            }
            feedback.PlayShot();
        }

        void FireBomb()
        {
            if (Manager.State.stats.missiles <= 0) return;
            Manager.State.stats.missiles--;
            for (int i = pool.Active.Count - 1; i >= 0; i--)
            {
                var actor = pool.Active[i];
                if (actor.Role == ActorRole.Chicken || actor.Role == ActorRole.Egg) actor.Hurt(actor.HP);
                else if (actor.Role == ActorRole.Boss) actor.Hurt(Mathf.CeilToInt(actor.MaxHP * bossBombFraction));
            }
            feedback.Bomb(ship.Position);
            Manager.NotifyStatsChanged();
        }

        bool HasRoundTargets()
        {
            foreach (var actor in pool.Active)
                if (actor.Role == ActorRole.Chicken || actor.Role == ActorRole.Asteroid) return true;
            return false;
        }

        void SpawnWave()
        {
            Rect bounds = Bounds();
            int callerIndex = Mathf.Min(2,wave.count - 1);
            for (int i = 0; i < wave.count; i++)
            {
                if (wave.kind == RoundKind.Asteroids)
                {
                    float x = Mathf.Lerp(bounds.xMin + .6f, bounds.xMax - .6f, (float)random.NextDouble());
                    pool.Rent(wave.actorPrefab, this, new Vector2(x, bounds.yMax + 1.2f + i * .44f),
                        Vector2.down * (wave.moveSpeed * (.8f + .4f * (float)random.NextDouble())), wave.health);
                    continue;
                }
                Vector2 slot = FormationSlot(i, wave.formation, bounds);
                var path = wave.waypoints;
                Vector2 start = path != null && path.Length > 0 ? slot + path[0] : slot + Vector2.up * 6f;
                bool isCaller = i == callerIndex && wave.roosterPrefab;
                var chicken = pool.Rent(isCaller ? wave.roosterPrefab : wave.actorPrefab, this, start,
                    default, isCaller ? Mathf.Max(1,wave.roosterHealth) : wave.health);
                chicken.Slot = slot; chicken.Waypoints = path; chicken.Progress = -i * .07f;
                chicken.Diver = !isCaller && random.NextDouble() < wave.diverFraction;
                if (isCaller) rooster = chicken;
                chicken.FireTimer = wave.fireInterval * (.65f + (float)random.NextDouble());
            }
        }

        void StepTactics(float dt)
        {
            waveElapsed += dt;
            if (!flankResolved)
            {
                if (!flankWinding && (waveElapsed >= wave.flankDelay || !HasRoundTargets()))
                {
                    flankWinding = true;
                    flankElapsed = 0;
                }
                if (flankWinding && (flankElapsed += dt) >= Mathf.Max(.25f,wave.flankTelegraph))
                {
                    flankResolved = true;
                    if ((wave.flankSides & FlankSides.Left) != 0) SpawnFlank(-1);
                    if ((wave.flankSides & FlankSides.Right) != 0) SpawnFlank(1);
                    int remaining = wave.flankCenterDivers;
                    foreach (var actor in pool.Active)
                    {
                        if (remaining <= 0) break;
                        if (actor.Role != ActorRole.Chicken || actor == rooster || actor.Diving || actor.Sweeping ||
                            Mathf.Abs(actor.Slot.x) > 1.7f || actor.Progress < 6f / wave.moveSpeed) continue;
                        BeginDive(actor,new Vector2(actor.Slot.x,Bounds().yMin),wave.flankDiveSpeed,true);
                        remaining--;
                    }
                }
            }

            if (callResolved) return;
            if (!rooster || !rooster.Live) { callResolved = true; callWinding = false; return; }
            if (!callWinding)
            {
                if (rooster.Progress < 6f / wave.moveSpeed || waveElapsed < wave.roosterDelay + 6f / wave.moveSpeed)
                    return;
                callWinding = true;
            }
            crowElapsed += dt;
            float duration = Mathf.Max(.25f,wave.roosterWindup);
            rooster.SetCallWarning(true, crowElapsed / duration);
            if (crowElapsed < duration) return;
            callResolved = true; callWinding = false;
            rooster.SetCallWarning(false, 0);
            feedback.PlayRoosterCall();
            Vector2 target = ship.Position;
            foreach (var actor in pool.Active)
            {
                if (actor.Role != ActorRole.Chicken || actor == rooster || actor.Diving || actor.Sweeping ||
                    actor.Progress < 6f / wave.moveSpeed) continue;
                float offset = Mathf.Clamp(actor.Slot.x, -3f, 3f) * wave.roosterDiveSpread;
                BeginDive(actor, target + Vector2.right * offset, wave.roosterDiveSpeed, true);
            }
        }

        void SpawnFlank(int side)
        {
            Rect bounds = Bounds();
            for (int i = 0; i < wave.flankCountPerSide; i++)
            {
                float y = 1.6f - i * .61f;
                float edge = side < 0 ? bounds.xMin : bounds.xMax;
                var actor = pool.Rent(wave.actorPrefab, this, new Vector2(edge + side * (.75f + i * .57f),y),default,wave.health);
                actor.Sweeping = true;
                actor.SweepTarget = new Vector2(side * Mathf.Min(bounds.width * .16f,2.35f),y - .35f);
            }
        }

        static void BeginDive(Actor actor, Vector2 target, float speed, bool returnAfter)
        {
            actor.Diving = true;
            actor.ReturnAfterDive = returnAfter;
            actor.Velocity = (target - actor.Position).normalized * Mathf.Max(.1f,speed);
            if (actor.Velocity.y > -1f) actor.Velocity.y = -1f;
        }

        static Vector2 FormationSlot(int index, Formation formation, Rect bounds)
        {
            int columns = formation == Formation.Cluster ? 6 : 5;
            int row = index / columns, column = index % columns;
            float mid = (columns - 1) * .5f;
            float spacing = Mathf.Min(formation == Formation.Cluster ? .86f : 1.20f, bounds.width / (columns + 1));
            return new Vector2((column - mid) * spacing,
                3.65f - row * .62f - (formation == Formation.Chevron ? Mathf.Abs(column - mid) * .32f : 0f));
        }

        void StepActors(float dt)
        {
            diveTimer -= dt;
            Rect viewport = Bounds();
            for (int i = pool.Active.Count - 1; i >= 0; i--)
            {
                var actor = pool.Active[i];
                if (!actor.Live) continue;
                switch (actor.Role)
                {
                    case ActorRole.Chicken: StepChicken(actor, dt, viewport); break;
                    case ActorRole.Boss: actor.Boss.Step(dt); break;
                    default:
                        var next = actor.Position + actor.Velocity * dt;
                        if (State == StageState.Salvage && WaveTuning.IsSalvage(actor.Role))
                        {
                            next.x = Mathf.Clamp(next.x, viewport.xMin + .26f, viewport.xMax - .26f);
                            next.y = Mathf.Max(next.y, viewport.yMin + salvageRestHeight);
                            actor.StepTo(next);
                            break;
                        }
                        if (next.y < viewport.yMin - 1.25f ||
                            (actor.Role == ActorRole.Laser && next.y > viewport.yMax + 1f))
                            actor.Recycle();
                        else actor.StepTo(next);
                        break;
                }
            }
            if (State != StageState.Salvage) TacticalDisplayChanged?.Invoke();
        }

        void StepChicken(Actor actor, float dt, Rect bounds)
        {
            float duration = 6f / wave.moveSpeed;
            if (actor.Sweeping)
            {
                Vector2 next = Vector2.MoveTowards(actor.Position,actor.SweepTarget,wave.flankSweepSpeed * dt);
                actor.StepTo(next);
                if ((next - actor.SweepTarget).sqrMagnitude <= .0025f)
                {
                    actor.Sweeping = false;
                    BeginDive(actor,ship.Position,wave.flankDiveSpeed,false);
                }
                return;
            }
            actor.Progress += dt;
            if (!actor.Diving && actor.Progress < duration)
            {
                float t = Mathf.Clamp01(actor.Progress / duration);
                var p = actor.Waypoints;
                if (p != null && p.Length >= 2)
                {
                    Vector2 offset = (1 - t) * (1 - t) * p[0] + 2 * t * (1 - t) * p[1];
                    actor.StepTo(actor.Slot + offset);
                }
                else actor.StepTo(actor.Slot + Vector2.up * (6 * (1 - t)));
                return;
            }
            if (actor.Diving)
            {
                var next = actor.Position + actor.Velocity * dt;
                if (next.y < bounds.yMin - 1f)
                {
                    if (!actor.ReturnAfterDive) actor.Recycle();
                    else
                    {
                        actor.ReturnAfterDive = actor.Diving = actor.Diver = false;
                        actor.Progress = -.24f;
                        actor.WarpTo(actor.Slot + (actor.Waypoints != null && actor.Waypoints.Length > 0 ? actor.Waypoints[0] : Vector2.up * 6f));
                    }
                }
                else actor.StepTo(next);
                return;
            }
            if (actor.Diver && diveTimer <= 0)
            {
                BeginDive(actor,ship.Position,wave.moveSpeed + 2.7f,false);
                diveTimer = Mathf.Max(.7f, 2.8f - level.stageNumber * .52f);
                return;
            }
            actor.StepTo(actor.Slot + new Vector2(Mathf.Sin(actor.Progress * 1.7f) * .18f, 0));
            if (actor.Diver) return;
            actor.FireTimer -= dt;
            if (actor.FireTimer > 0) return;
            actor.FireTimer = wave.fireInterval * (.65f + .8f * (float)random.NextDouble());
            EggFan(actor.Position, Vector2.down, 1, 0);
            feedback.PlayCluck();
        }

        void SpawnBoss()
        {
            bossSpawned = true;
            boss = pool.Rent(level.bossPrefab, this, new Vector2(0, Bounds().yMax + 1.3f), default, level.bossHealth);
            boss.Boss.Initialize(boss, this);
            feedback.PlayBossMusic();
            TacticalDisplayChanged?.Invoke();
        }

        public void SummonAdds()
        {
            Actor template = null;
            foreach (var pattern in level.rounds)
                if (pattern.kind == RoundKind.Chickens) { template = pattern.actorPrefab; break; }
            if (!template) return;
            int alive = 0;
            foreach (var actor in pool.Active) if (actor.Role == ActorRole.Chicken) alive++;
            if (alive >= 4) return;
            for (int i = 0; i < 2; i++)
            {
                Vector2 slot = new((i == 0 ? -1 : 1) * Mathf.Min(2.55f, Bounds().width * .32f), 2f);
                var add = pool.Rent(template, this, slot + Vector2.up * 4f, default, WaveTuning.ChickenHealth(level.stageNumber, Manager.State.round));
                add.Slot = slot;
                add.Waypoints = new[] { Vector2.up * 4f, new Vector2(i == 0 ? -2 : 2, 1.8f) };
                add.FireTimer = 1.25f;
            }
        }

        public void EggFan(Vector2 location, Vector2 direction, int count, float spacing)
        {
            direction = direction.sqrMagnitude < .001f ? Vector2.down : direction.normalized;
            for (int i = 0; i < count; i++)
            {
                Vector2 heading = Quaternion.Euler(0, 0, (i - (count - 1) * .5f) * spacing) * direction;
                pool.Rent(eggPrefab, this, location, heading * (2.6f + .65f * level.stageNumber), 1);
            }
        }

        public void OnDestroyed(ActorRole role, Vector2 at)
        {
            if (!AcceptsContacts) return;
            switch (role)
            {
                case ActorRole.Chicken:
                    Manager.State.Award(100); kills++;
                    if (kills % 2 == 1 || (!bossSpawned && !HasRoundTargets()))
                        pool.Rent(foodPrefab, this, at, Vector2.down * foodFallSpeed, 1);
                    if (kills % 5 == 3) pool.Rent(giftPrefab, this, at + Vector2.right * .36f, Vector2.down * giftFallSpeed, 1);
                    feedback.Explode(at, false);
                    break;
                case ActorRole.Asteroid: Manager.State.Award(45); feedback.Explode(at, false); break;
                case ActorRole.Egg: feedback.EggBreak(at); break;
                case ActorRole.Boss:
                    bossDefeated = true;
                    Manager.State.Award(1800 * level.stageNumber);
                    pool.Rent(foodPrefab, this, at + Vector2.left * .38f, Vector2.down * foodFallSpeed, 1);
                    pool.Rent(giftPrefab, this, at + Vector2.right * .38f, Vector2.down * giftFallSpeed, 1);
                    feedback.Explode(at, true);
                    break;
            }
            Manager.NotifyStatsChanged();
        }

        public void Pickup(ActorRole role, Vector2 location)
        {
            if (role == ActorRole.Food) { Manager.State.Award(75); Manager.State.CollectFood(25); }
            else if (role == ActorRole.Gift) Manager.State.stats.UpgradePower();
            feedback.PlayPickup();
            Manager.NotifyStatsChanged();
        }

        public void PlayerHit()
        {
            var stats = Manager.State.stats;
            stats.lives--;
            stats.power = Mathf.Max(1, stats.power - 1);
            feedback.ShipHit(ship.Position);
            if (stats.lives > 0) { Manager.NotifyStatsChanged(); return; }
            Manager.State.RestartLevel();
            Manager.Save();
            pool.Clear(); input.Clear();
            SetState(StageState.GameOver);
            Manager.NotifyStatsChanged();
        }

        void FinishStage()
        {
            pool.Clear(); input.Clear();
            if (!Manager.HasNextLevel)
            {
                SetState(StageState.Victory);
                Manager.Victory();
            }
            else
            {
                timer = transitionSeconds;
                Manager.CheckpointNextLevel();
                SetState(StageState.Transition);
            }
        }

        StageState previousState;
        public void Pause()
        {
            if (!AcceptsContacts && State != StageState.Intro) return;
            previousState = State; SetState(StageState.Paused);
            Time.timeScale = 0; input.Clear(); move = default; mouseTarget = null; fire = bomb = false;
        }
        public void Resume()
        {
            if (State != StageState.Paused) return;
            Time.timeScale = 1; input.Clear(); SetState(previousState);
        }
        public void Retry()
        {
            if (State != StageState.GameOver) return;
            ship.ResetShip();
            BeginRound();
        }
        public void MainMenu() => Manager.MainMenu();
        void SetState(StageState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke();
        }
    }
}
