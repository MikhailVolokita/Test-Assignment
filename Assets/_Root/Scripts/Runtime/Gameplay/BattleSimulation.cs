using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeBlast
{
    public enum BattleStatus { Ready, Playing, Paused, Won, Lost }
    public enum BallRemoval { Merged, Destroyed }

    public readonly struct BattleResult
    {
        public readonly bool Won;
        public readonly float Duration;
        public readonly int Coins;
        public readonly int Merges;
        public readonly int DestroyedGenerators;
        public readonly int DestroyedEnemies;
        public readonly int Gems;

        public BattleResult(bool won, float duration, int coins, int merges, int generators, int gems = 0, int enemies = 0)
        {
            Won = won;
            Duration = duration;
            Coins = coins;
            Merges = merges;
            DestroyedGenerators = generators;
            DestroyedEnemies = enemies;
            Gems = gems;
        }
    }

    public sealed class BallState
    {
        public int Id { get; internal set; }
        public BallTierSettings Tier { get; internal set; }
        public bool IsGenerator { get; internal set; }
        public BallTierSettings SpawnTier { get; internal set; }
        public float Health { get; internal set; }
        public int MaxHealth { get; internal set; }
        public float Radius { get; internal set; }
        public Vector2 Position { get; internal set; }
        public Vector2 PreviousPosition { get; internal set; }
        public Vector2 Velocity { get; internal set; }
        public float SpawnClock { get; internal set; }
        public float Age { get; internal set; }
        public bool IsEntering { get; internal set; }
        internal Vector2 EntryTarget;
    }

    public sealed class ProjectileState
    {
        public int Id { get; internal set; }
        public Vector2 Position { get; internal set; }
        public Vector2 PreviousPosition { get; internal set; }
        public float Damage { get; internal set; }
    }

    // Pure gameplay state. No scene objects, physics impulses, UI, tweening, or coroutines.
    public sealed class BattleSimulation
    {
        public event Action<BallState> BallSpawned;
        public event Action<BallState, BallRemoval> BallRemoved;
        public event Action<BallState, float> BallHit;
        public event Action<BallState> BallMerged;
        public event Action<ProjectileState> ProjectileSpawned;
        public event Action<ProjectileState> ProjectileRemoved;
        public event Action CannonFired;
        public event Action<BattleStatus> StatusChanged;
        public event Action<BattleResult> Completed;

        public IReadOnlyList<BallState> Balls => balls;
        public IReadOnlyList<ProjectileState> Projectiles => projectiles;
        public BattleStatus Status { get; private set; } = BattleStatus.Ready;
        public float Elapsed { get; private set; }
        public int Coins { get; private set; }
        public int MergeCount { get; private set; }
        public int DestroyedGenerators { get; private set; }
        public int DestroyedEnemies { get; private set; }
        public int Gems { get; private set; }
        public int SpawnedWaves => nextWave;
        public float CannonX { get; private set; }
        public float PreviousCannonX { get; private set; }
        public float TargetX { get; private set; }
        public float CannonMinX { get; private set; }
        public float CannonMaxX { get; private set; }
        public float CannonY { get; private set; }
        public float FloorY { get; private set; }

        private readonly BattleSettings settings;
        private readonly CannonSettings cannon;
        private readonly ProjectileSettings projectile;
        private readonly List<BallState> balls = new List<BallState>(32);
        private readonly List<ProjectileState> projectiles = new List<ProjectileState>(128);
        private readonly Stack<ProjectileState> freeProjectiles = new Stack<ProjectileState>(128);
        private System.Random random;
        private int nextId;
        private int nextWave;
        private bool spawnNextWhenFieldCleared;
        private double scheduleTimeOffset;
        private readonly List<ScheduledGenerator> scheduledGenerators = new List<ScheduledGenerator>();
        private readonly struct ScheduledGenerator
        {
            public readonly BattleSettings.GeneratorWave Wave;
            public readonly float Time;
            public readonly int Order;
            public ScheduledGenerator(BattleSettings.GeneratorWave wave, float time, int order)
            {
                Wave = wave; Time = time; Order = order;
            }
        }
        private float fireClock;
        private float fireInterval;
        private float damage;
        private Vector2 muzzleScale = Vector2.one;
        private Vector2 muzzleOffset;

        public void SetMuzzleTransform(Vector2 scale, Vector2 offset)
        {
            muzzleScale = scale;
            muzzleOffset = offset;
        }

        public void SetSceneLayout(float cannonY, float floorY)
        {
            CannonY = cannonY;
            FloorY = floorY;
        }

        public BattleSimulation(BattleSettings settings, CannonSettings cannon, ProjectileSettings projectile)
        {
            this.settings = settings;
            this.cannon = cannon;
            this.projectile = projectile;
            SetSceneLayout(cannon.CenterY, settings.FloorY);
            var error = settings.GetValidationError(cannon, projectile);
            if (error != null) throw new ArgumentException(error);
            SetMovementBounds(-settings.Width * 0.5f, settings.Width * 0.5f, cannon.HitRadius, cannon.HitRadius);
            SetCombatStats(cannon.FireInterval, cannon.Damage);
            for (int i = 0; i < projectile.PrewarmCount; i++) freeProjectiles.Push(new ProjectileState());
        }

        public void SetCombatStats(float secondsBetweenVolleys, float projectileDamage)
        {
            fireInterval = Mathf.Max(0.005f, secondsBetweenVolleys);
            damage = Mathf.Max(0.01f, projectileDamage);
        }

        public void Start(int levelNumber = 1)
        {
            // Restart listeners must clear their views on Ready before new spawn events arrive.
            SetStatus(BattleStatus.Ready);
            balls.Clear();
            for (int i = 0; i < projectiles.Count; i++) freeProjectiles.Push(projectiles[i]);
            projectiles.Clear();
            random = new System.Random(settings.RandomSeed);
            nextId = nextWave = Coins = MergeCount = DestroyedGenerators = DestroyedEnemies = Gems = 0;
            Elapsed = fireClock = 0f;
            CannonX = PreviousCannonX = TargetX = Mathf.Clamp(0f, CannonMinX, CannonMaxX);
            spawnNextWhenFieldCleared = settings.Levels != null && settings.Levels.GetGameplayLevel(levelNumber)?.SpawnNextWhenFieldCleared == true;
            scheduleTimeOffset = 0f;
            scheduledGenerators.Clear();
            foreach (var wave in settings.GetWaves(levelNumber))
                for (int i = 0; i < wave.Count; i++)
                    scheduledGenerators.Add(new ScheduledGenerator(wave, wave.Time + i * wave.Spacing, scheduledGenerators.Count));
            scheduledGenerators.Sort((a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) : a.Order.CompareTo(b.Order));
            AddDueWaves();
            var initialBalls = settings.GetInitialBalls(levelNumber);
            if (initialBalls != null) foreach (var initial in initialBalls)
                SpawnBall(initial.Tier, FromTop(initial.PositionFromTop), initial.Direction, settings.SideEntryEnabled);
            SetStatus(BattleStatus.Playing);
        }

        public void SetTargetX(float value)
        {
            TargetX = Mathf.Clamp(value, CannonMinX, CannonMaxX);
        }

        public void SetMovementBounds(float leftEdge, float rightEdge, float leftExtent, float rightExtent)
        {
            CannonMinX = leftEdge + Mathf.Max(0f, leftExtent) + Mathf.Max(0f, cannon.LeftMovementOffset);
            CannonMaxX = rightEdge - Mathf.Max(0f, rightExtent) - Mathf.Max(0f, cannon.RightMovementOffset);
            if (CannonMinX > CannonMaxX) CannonMinX = CannonMaxX = (leftEdge + rightEdge) * 0.5f;
            TargetX = Mathf.Clamp(TargetX, CannonMinX, CannonMaxX);
            CannonX = Mathf.Clamp(CannonX, CannonMinX, CannonMaxX);
            PreviousCannonX = Mathf.Clamp(PreviousCannonX, CannonMinX, CannonMaxX);
        }

        public void Pause()
        {
            if (Status == BattleStatus.Playing) SetStatus(BattleStatus.Paused);
        }

        public void Resume()
        {
            if (Status == BattleStatus.Paused) SetStatus(BattleStatus.Playing);
        }

        public void Step(float dt)
        {
            if (Status != BattleStatus.Playing || dt <= 0f) return;
            Elapsed += dt;
            PreviousCannonX = CannonX;
            CannonX = Mathf.Lerp(CannonX, TargetX, Mathf.Clamp01(dt * cannon.FollowSharpness));
            fireClock -= dt;
            while (fireClock <= 0f)
            {
                fireClock += fireInterval;
                Fire();
            }
            AddDueWaves();

            // Newborn balls may be hit/merged now, but start moving on the following tick.
            int movingCount = balls.Count;
            for (int i = 0; i < movingCount; i++)
            {
                var ball = balls[i];
                ball.PreviousPosition = ball.Position;
                ball.Age += dt;
                float flightTime = dt;
                if (ball.IsEntering)
                {
                    float distance = Mathf.Abs(ball.EntryTarget.x - ball.Position.x);
                    float speed = Mathf.Max(0.01f, settings.SideEntrySpeed);
                    float entryTime = Mathf.Min(flightTime, distance / speed);
                    ball.Position = Vector2.MoveTowards(ball.Position, ball.EntryTarget, speed * entryTime);
                    flightTime -= entryTime;
                    if (distance > speed * dt + 0.00001f) continue;
                    ball.Position = ball.EntryTarget;
                    ball.IsEntering = false;
                }
                ball.Position += ball.Velocity * (flightTime * settings.BallSpeedMultiplier);
                if (ball.IsGenerator)
                {
                    ball.SpawnClock += flightTime;
                    if (ball.SpawnClock >= settings.SpawnInterval && balls.Count < settings.SpawnObjectLimit)
                    {
                        ball.SpawnClock = 0f;
                        var position = ball.Position + Vector2.down * (ball.Radius + settings.SpawnOffset);
                        position = ClampPosition(position, ball.SpawnTier.CollisionRadius);
                        SpawnBall(ball.SpawnTier, position, new Vector2(RandomSign(), -0.7f));
                    }
                }
                Reflect(ball);
                float contactRadius = ball.Radius + cannon.HitRadius;
                if (!settings.CannonInvincible && (ball.Position - new Vector2(CannonX, CannonY)).sqrMagnitude < contactRadius * contactRadius)
                {
                    Finish(false);
                    return;
                }
            }

            MoveProjectiles(dt);
            MergeBalls();
            if (spawnNextWhenFieldCleared && balls.Count == 0 && nextWave > 0 && nextWave < scheduledGenerators.Count)
            {
                // Shift only the spawn schedule; battle time and rewards keep their actual values.
                scheduleTimeOffset = Math.Min(scheduleTimeOffset, (double)Elapsed - scheduledGenerators[nextWave].Time);
                AddDueWaves();
            }
            if (balls.Count == 0 && nextWave == scheduledGenerators.Count) Finish(true);
        }

        private Vector2 FromTop(Vector2 position) => new Vector2(position.x, settings.Height - position.y);
        private float RandomSign() => random.Next(2) == 0 ? -1f : 1f;

        private BallState SpawnBall(BallTierSettings tier, Vector2 position, Vector2 direction, bool sideEntry = false)
        {
            var ball = new BallState
            {
                Id = ++nextId,
                Tier = tier,
                Health = tier.Nominal,
                MaxHealth = tier.Nominal,
                Radius = tier.CollisionRadius,
                Position = position,
                PreviousPosition = position,
                Velocity = SafeDirection(direction) * settings.BallSpeed
            };
            if (sideEntry) BeginSideEntry(ball, tier.VisualDiameter * tier.VisualScale * 0.5f);
            balls.Add(ball);
            BallSpawned?.Invoke(ball);
            return ball;
        }

        private void AddDueWaves()
        {
            while (nextWave < scheduledGenerators.Count && Elapsed >= scheduledGenerators[nextWave].Time + scheduleTimeOffset)
            {
                var wave = scheduledGenerators[nextWave++].Wave;
                var position = ClampPosition(FromTop(wave.PositionFromTop), settings.GeneratorRadius);
                var generator = new BallState
                {
                    Id = ++nextId,
                    IsGenerator = true,
                    Tier = wave.Tier,
                    SpawnTier = settings.GetSpawnTier(wave),
                    Health = wave.Health,
                    MaxHealth = wave.Health,
                    Radius = settings.GeneratorRadius,
                    Position = position,
                    PreviousPosition = position,
                    Velocity = wave.Velocity
                };
                if (settings.SideEntryEnabled) BeginSideEntry(generator, settings.GeneratorRadius * settings.GeneratorVisualScale);
                balls.Add(generator);
                BallSpawned?.Invoke(generator);
            }
        }

        private void BeginSideEntry(BallState ball, float visualRadius)
        {
            float radius = Mathf.Max(ball.Radius, visualRadius);
            float side = ball.Position.x < 0f ? -1f : ball.Position.x > 0f ? 1f : ball.Velocity.x < 0f ? 1f : -1f;
            ball.EntryTarget = ClampPosition(ball.Position, ball.Radius);
            float horizontalLimit = Mathf.Max(0f, settings.Width * 0.5f - radius);
            ball.EntryTarget.x = Mathf.Clamp(ball.EntryTarget.x, -horizontalLimit, horizontalLimit);
            // Keep the entire artwork outside the camera initially, even with a larger visual scale.
            ball.Position = new Vector2(side * (settings.Width * 0.5f + radius + 0.05f), ball.EntryTarget.y);
            ball.PreviousPosition = ball.Position;
            ball.IsEntering = true;
        }

        private void Fire()
        {
            foreach (var offset in cannon.MuzzleOffsets)
            {
                var shot = freeProjectiles.Count > 0 ? freeProjectiles.Pop() : new ProjectileState();
                shot.Id = ++nextId;
                shot.Position = new Vector2(CannonX, CannonY) + muzzleOffset + Vector2.Scale(offset, muzzleScale);
                shot.PreviousPosition = shot.Position;
                shot.Damage = damage;
                projectiles.Add(shot);
                ProjectileSpawned?.Invoke(shot);
            }
            CannonFired?.Invoke();
        }

        private void MoveProjectiles(float dt)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var shot = projectiles[i];
                shot.PreviousPosition = shot.Position;
                var position = shot.Position;
                position.y += projectile.Speed * dt;
                shot.Position = position;
                BallState nearest = null;
                foreach (var ball in balls)
                {
                    if (Mathf.Abs(shot.Position.x - ball.Position.x) < ball.Radius + projectile.HitPadding
                        && shot.Position.y > ball.Position.y - ball.Radius
                        && shot.PreviousPosition.y < ball.Position.y + ball.Radius
                        && (nearest == null || ball.Position.y < nearest.Position.y)) nearest = ball;
                }
                if (nearest != null)
                {
                    float appliedDamage = Mathf.Min(nearest.Health, shot.Damage);
                    nearest.Health = Mathf.Max(0f, nearest.Health - appliedDamage);
                    BallHit?.Invoke(nearest, appliedDamage);
                    RemoveProjectile(i);
                    if (nearest.Health == 0)
                    {
                        Coins += nearest.IsGenerator ? settings.GeneratorKillReward : nearest.Tier.KillReward;
                        if (nearest.IsGenerator) DestroyedGenerators++;
                        else DestroyedEnemies++;
                        if (settings.Rewards != null) AddGems(nearest.IsGenerator ? settings.Rewards.GeneratorGems : settings.Rewards.EnemyGems);
                        balls.Remove(nearest);
                        BallRemoved?.Invoke(nearest, BallRemoval.Destroyed);
                    }
                }
                else if (shot.Position.y > settings.Height + projectile.VisualSize.y) RemoveProjectile(i);
            }
        }

        private void RemoveProjectile(int index)
        {
            var shot = projectiles[index];
            projectiles.RemoveAt(index);
            ProjectileRemoved?.Invoke(shot);
            freeProjectiles.Push(shot);
        }

        private void MergeBalls()
        {
            // Each recipe increases the nominal and removes one active object, so chains terminate.
            for (int i = 0; i < balls.Count; i++)
            {
                var a = balls[i];
                if (a.IsEntering || a.IsGenerator || !settings.MergeRecipes.TryGetResult(a.Tier, out var result)) continue;
                for (int j = i + 1; j < balls.Count; j++)
                {
                    var b = balls[j];
                    if (b.IsEntering || b.IsGenerator || a.Tier != b.Tier) continue;
                    float distance = a.Tier.MergeRadius + b.Tier.MergeRadius;
                    if ((a.Position - b.Position).sqrMagnitude > distance * distance) continue;
                    var position = ClampPosition((a.Position + b.Position) * 0.5f, result.CollisionRadius);
                    var direction = (a.Velocity + b.Velocity) * 0.5f;
                    if (direction.sqrMagnitude < 0.00050625f) direction = a.Velocity;
                    balls.RemoveAt(j);
                    balls.RemoveAt(i);
                    BallRemoved?.Invoke(a, BallRemoval.Merged);
                    BallRemoved?.Invoke(b, BallRemoval.Merged);
                    var merged = SpawnBall(result, position, direction);
                    MergeCount++;
                    BallMerged?.Invoke(merged);
                    // Start again: a newborn can merge with an earlier ball in this same tick.
                    i = -1;
                    break;
                }
            }
        }

        private static Vector2 SafeDirection(Vector2 direction) => direction.sqrMagnitude > 0.000001f ? direction.normalized : Vector2.down;

        private Vector2 ClampPosition(Vector2 position, float radius)
        {
            position.x = Mathf.Clamp(position.x, -settings.Width * 0.5f + radius, settings.Width * 0.5f - radius);
            position.y = Mathf.Clamp(position.y, FloorY + radius, settings.Height - radius);
            return position;
        }

        private void Reflect(BallState ball)
        {
            var position = ball.Position;
            var velocity = ball.Velocity;
            float left = -settings.Width * 0.5f + ball.Radius;
            float right = settings.Width * 0.5f - ball.Radius;
            if (position.x < left) { position.x = left; velocity.x = Mathf.Abs(velocity.x); }
            if (position.x > right) { position.x = right; velocity.x = -Mathf.Abs(velocity.x); }
            if (position.y <= FloorY + ball.Radius) { position.y = FloorY + ball.Radius; velocity.y = Mathf.Abs(velocity.y); }
            if (position.y > settings.Height - ball.Radius) { position.y = settings.Height - ball.Radius; velocity.y = -Mathf.Abs(velocity.y); }
            ball.Position = position;
            ball.Velocity = velocity;
        }

        private void Finish(bool won)
        {
            if (Status != BattleStatus.Playing) return;
            if (won && settings.Rewards != null) AddGems(settings.Rewards.VictoryGems);
            SetStatus(won ? BattleStatus.Won : BattleStatus.Lost);
            Completed?.Invoke(new BattleResult(won, Elapsed, Coins, MergeCount, DestroyedGenerators, Gems, DestroyedEnemies));
        }

        private void AddGems(int amount) => Gems = (int)Math.Min(int.MaxValue, (long)Gems + Math.Max(0, amount));

        private void SetStatus(BattleStatus value)
        {
            Status = value;
            StatusChanged?.Invoke(value);
        }
    }
}
