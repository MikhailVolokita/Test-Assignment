#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeBlast
{
    // Deterministic behavior checks. Editor-only; not included in a player build.
    public static class BattleSimulationChecks
    {
        private sealed class Fixture : IDisposable
        {
            public readonly BattleSettings Battle = ScriptableObject.CreateInstance<BattleSettings>();
            public readonly CannonSettings Cannon = ScriptableObject.CreateInstance<CannonSettings>();
            public readonly ProjectileSettings Projectile = ScriptableObject.CreateInstance<ProjectileSettings>();
            public readonly MergeRecipeSettings Recipes = ScriptableObject.CreateInstance<MergeRecipeSettings>();
            public readonly LevelsSettings Levels = ScriptableObject.CreateInstance<LevelsSettings>();
            public readonly List<BallTierSettings> Tiers = new List<BallTierSettings>();

            public Fixture()
            {
                foreach (int n in new[] { 8, 16, 32, 2048 })
                {
                    var tier = ScriptableObject.CreateInstance<BallTierSettings>();
                    tier.Nominal = n;
                    tier.KillReward = n / 4;
                    tier.CollisionRadius = 0.3f;
                    tier.MergeRadius = 0.3f;
                    Tiers.Add(tier);
                }
                Recipes.Recipes.Add(new MergeRecipeSettings.Recipe { Ingredient = Tiers[0], Result = Tiers[1] });
                Recipes.Recipes.Add(new MergeRecipeSettings.Recipe { Ingredient = Tiers[1], Result = Tiers[2] });
                Battle.BallTiers = Tiers;
                Battle.Levels = Levels;
                Battle.MergeRecipes = Recipes;
                Battle.SpawnTier = Tiers[0];
                Battle.SideEntryEnabled = false;
                Battle.Waves.Add(new BattleSettings.GeneratorWave { Time = 10000f });
                Cannon.CenterY = -10f;
            }

            public void Add(int tier, Vector2 position)
            {
                Battle.InitialBalls.Add(new BattleSettings.InitialBall { Tier = Tiers[tier], PositionFromTop = new Vector2(position.x, Battle.Height - position.y) });
            }

            public BattleSimulation Start()
            {
                var sim = new BattleSimulation(Battle, Cannon, Projectile);
                sim.Start();
                foreach (var ball in sim.Balls) ball.Velocity = Vector2.zero;
                return sim;
            }

            public void Dispose()
            {
                foreach (var tier in Tiers) UnityEngine.Object.DestroyImmediate(tier);
                UnityEngine.Object.DestroyImmediate(Recipes);
                UnityEngine.Object.DestroyImmediate(Levels);
                UnityEngine.Object.DestroyImmediate(Battle);
                UnityEngine.Object.DestroyImmediate(Cannon);
                UnityEngine.Object.DestroyImmediate(Projectile);
            }
        }

        public static string Run()
        {
            var passed = new List<string>();
            Check(passed, "Clearing the field advances one arrival at a time and wins only after all five spawners", () =>
            {
                using (var f = new Fixture())
                {
                    var level = new LevelsSettings.GameplayLevel { SpawnNextWhenFieldCleared = true };
                    level.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[0], Count = 5, Spacing = 12f, Health = 1, PositionFromTop = new Vector2(0f, 5f), Velocity = Vector2.zero });
                    f.Levels.GameplayLevels.Add(level); f.Projectile.Speed = 10000f;
                    var sim = new BattleSimulation(f.Battle, f.Cannon, f.Projectile);
                    int arrivals = 0, completions = 0;
                    sim.BallSpawned += ball => { if (ball.IsGenerator) arrivals++; };
                    sim.Completed += result => { Require(result.Won); completions++; };
                    sim.SetCombatStats(.02f, 1f); sim.Start();
                    for (int i = 1; i <= 5; i++)
                    {
                        sim.Step(.02f);
                        Require(sim.DestroyedGenerators == i && arrivals == Mathf.Min(i + 1, 5));
                        Require(sim.Status == (i < 5 ? BattleStatus.Playing : BattleStatus.Won));
                    }
                    Require(completions == 1 && sim.Elapsed < 1f);
                    sim.Start(); Require(arrivals == 6 && sim.SpawnedWaves == 1 && sim.Elapsed == 0f);
                }
            });
            Check(passed, "A normal ball blocks early advance even after its spawner is destroyed", () =>
            {
                using (var f = new Fixture())
                {
                    var level = new LevelsSettings.GameplayLevel { SpawnNextWhenFieldCleared = true };
                    level.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[0], Count = 2, Spacing = 12f, Health = 1, PositionFromTop = new Vector2(0f, 5f), Velocity = Vector2.zero });
                    level.InitialBalls.Add(new BattleSettings.InitialBall { Tier = f.Tiers[0], PositionFromTop = new Vector2(3f, 3f) });
                    f.Levels.GameplayLevels.Add(level); f.Projectile.Speed = 10000f;
                    var sim = f.Start(); sim.SetCombatStats(.02f, 100f);
                    sim.Step(.02f);
                    Require(sim.DestroyedGenerators == 1 && sim.SpawnedWaves == 1 && sim.Balls.Count == 1 && !sim.Balls[0].IsGenerator);
                    var survivor = sim.Balls[0]; survivor.Position = survivor.PreviousPosition = new Vector2(0f, 10f);
                    sim.Step(.02f);
                    Require(sim.DestroyedEnemies == 1 && sim.SpawnedWaves == 2 && sim.Balls.Count == 1 && sim.Balls[0].IsGenerator);
                }
            });
            Check(passed, "Early arrival restarts the cooldown without changing battle time", () =>
            {
                using (var f = new Fixture())
                {
                    var level = new LevelsSettings.GameplayLevel { SpawnNextWhenFieldCleared = true };
                    level.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[0], Count = 3, Spacing = 10f, Health = 1, PositionFromTop = new Vector2(0f, 5f), Velocity = Vector2.zero });
                    f.Levels.GameplayLevels.Add(level); f.Projectile.Speed = 10000f; f.Battle.SpawnInterval = 10000f;
                    var sim = f.Start(); sim.SetCombatStats(1000f, 1f);
                    sim.Step(.02f); Require(sim.SpawnedWaves == 2 && Mathf.Approximately(sim.Elapsed, .02f));
                    sim.Step(9.9f); Require(sim.SpawnedWaves == 2);
                    sim.Step(.12f); Require(sim.SpawnedWaves == 3 && sim.Elapsed < 11f);
                    sim.Start(); sim.SetCombatStats(1000f, .01f);
                    sim.Step(9.9f); Require(sim.SpawnedWaves == 1);
                    sim.Step(.12f); Require(sim.SpawnedWaves == 2);
                }
            });
            Check(passed, "Field-clear advance respects the first arrival delay and can be disabled", () =>
            {
                using (var f = new Fixture())
                {
                    var level = new LevelsSettings.GameplayLevel { SpawnNextWhenFieldCleared = true };
                    level.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[0], Count = 2, Time = 2f, Spacing = 10f, Health = 1, PositionFromTop = new Vector2(0f, 5f), Velocity = Vector2.zero });
                    f.Levels.GameplayLevels.Add(level); f.Projectile.Speed = 10000f;
                    var sim = f.Start(); sim.Step(.02f);
                    Require(sim.Balls.Count == 0 && sim.SpawnedWaves == 0 && sim.Status == BattleStatus.Playing);
                    level.SpawnNextWhenFieldCleared = false; level.Spawners[0].Time = 0f;
                    sim.Start(); sim.SetCombatStats(1000f, 1f); sim.Step(.02f);
                    Require(sim.Balls.Count == 0 && sim.SpawnedWaves == 1 && sim.Status == BattleStatus.Playing);
                    sim.Step(10f); Require(sim.SpawnedWaves == 2);
                }
            });
            Check(passed, "Gameplay tiers and initial balls are selected per level and reset on restart", () =>
            {
                using (var f = new Fixture())
                {
                    var first = new LevelsSettings.GameplayLevel();
                    first.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[0], Health = 8 });
                    var second = new LevelsSettings.GameplayLevel();
                    second.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[3], Health = 2048 });
                    second.InitialBalls.Add(new BattleSettings.InitialBall { Tier = f.Tiers[1], PositionFromTop = new Vector2(2f, 3f) });
                    f.Levels.GameplayLevels.Add(first); f.Levels.GameplayLevels.Add(second);
                    f.Add(0, Vector2.zero); // Legacy initial balls must not leak into configured levels.
                    var sim = new BattleSimulation(f.Battle, f.Cannon, f.Projectile);
                    sim.Start(2);
                    Require(sim.Balls.Count == 2 && sim.Balls[0].Tier == f.Tiers[3] && sim.Balls[0].Health == 2048 && sim.Balls[1].Tier == f.Tiers[1]);
                    sim.Start(1);
                    Require(sim.Balls.Count == 1 && sim.Balls[0].Tier == f.Tiers[0] && sim.Balls[0].Health == 8);
                }
            });
            Check(passed, "Mixed spawners keep their own child tier independently of global defaults", () =>
            {
                using (var f = new Fixture())
                {
                    var level = new LevelsSettings.GameplayLevel();
                    level.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[1], SpawnTier = f.Tiers[3], PositionFromTop = new Vector2(-3f, 3f), Velocity = Vector2.zero });
                    level.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[2], PositionFromTop = new Vector2(3f, 3f), Velocity = Vector2.zero });
                    f.Levels.GameplayLevels.Add(level);
                    var sim = f.Start();
                    Require(sim.Balls[0].SpawnTier == f.Tiers[3] && sim.Balls[1].SpawnTier == f.Tiers[2]);
                    sim.Balls[0].SpawnClock = sim.Balls[1].SpawnClock = f.Battle.SpawnInterval;
                    sim.Step(.02f);
                    Require(sim.Balls.Count == 4 && sim.Balls[2].Tier == f.Tiers[3] && sim.Balls[3].Tier == f.Tiers[2]);
                }
            });
            Check(passed, "Count and spacing schedule every spawner in time order regardless of list order", () =>
            {
                using (var f = new Fixture())
                {
                    var level = new LevelsSettings.GameplayLevel();
                    level.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[1], Count = 2, Time = 1f, Spacing = 2f, Velocity = Vector2.zero });
                    level.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[0], Time = 0f, Velocity = Vector2.zero });
                    f.Levels.GameplayLevels.Add(level); f.Battle.SpawnInterval = 10000f;
                    var sim = f.Start();
                    Require(sim.Balls.Count == 1 && sim.Balls[0].Tier == f.Tiers[0]);
                    sim.Step(1f); Require(sim.Balls.Count == 2 && sim.SpawnedWaves == 2);
                    sim.Step(1f); Require(sim.Balls.Count == 2);
                    sim.Step(1f); Require(sim.Balls.Count == 3 && sim.SpawnedWaves == 3);
                }
            });
            Check(passed, "Victory waits for every counted spawner still scheduled to arrive", () =>
            {
                using (var f = new Fixture())
                {
                    var level = new LevelsSettings.GameplayLevel();
                    level.Spawners.Add(new BattleSettings.GeneratorWave { Tier = f.Tiers[0], Count = 2, Time = 0f, Spacing = 1f, Health = 1, PositionFromTop = new Vector2(0f, 5f), Velocity = Vector2.zero });
                    f.Levels.GameplayLevels.Add(level); f.Projectile.Speed = 10000f;
                    var sim = f.Start(); sim.SetCombatStats(1000f, 1f);
                    sim.Step(.02f);
                    Require(sim.Balls.Count == 0 && sim.Status == BattleStatus.Playing);
                    sim.Step(1f);
                    Require(sim.Balls.Count == 1 && sim.Status == BattleStatus.Playing);
                }
            });
            Check(passed, "Visual themes loop independently of the eleven gameplay setups", () =>
            {
                using (var f = new Fixture())
                {
                    for (int i = 0; i < 5; i++) f.Levels.Levels.Add(new LevelsSettings.Level());
                    for (int i = 0; i < 11; i++) f.Levels.GameplayLevels.Add(new LevelsSettings.GameplayLevel());
                    Require(f.Levels.GetLevel(6) == f.Levels.Levels[0] && f.Levels.GetLevel(12) == f.Levels.Levels[1]);
                    Require(f.Levels.GetGameplayLevel(12) == f.Levels.GameplayLevels[0]);
                    f.Levels.OverrideBackground = true; f.Levels.DebugLevelNumber = 3;
                    Require(f.Levels.GetDisplayedLevel(12) == f.Levels.Levels[2] && f.Levels.GetGameplayLevel(12) == f.Levels.GameplayLevels[0]);
                }
            });
            Check(passed, "Cannon movement uses independent left and right offsets from wheel edges", () =>
            {
                using (var f = new Fixture())
                {
                    f.Cannon.LeftMovementOffset = 0.25f; f.Cannon.RightMovementOffset = 0.75f;
                    var sim = f.Start(); sim.SetMovementBounds(-4f, 4f, 0.8f, 1.2f);
                    Require(Mathf.Approximately(sim.CannonMinX, -2.95f) && Mathf.Approximately(sim.CannonMaxX, 2.05f));
                    sim.SetTargetX(-100f); Require(Mathf.Approximately(sim.TargetX, -2.95f));
                    sim.SetTargetX(100f); Require(Mathf.Approximately(sim.TargetX, 2.05f));
                }
            });
            Check(passed, "Narrower movement bounds clamp target, current position and interpolation immediately", () =>
            {
                using (var f = new Fixture())
                {
                    var sim = f.Start(); sim.SetMovementBounds(-4f, 4f, 0.5f, 0.5f); sim.SetTargetX(100f);
                    for (int i = 0; i < 20; i++) sim.Step(0.02f);
                    sim.SetMovementBounds(-1f, 1f, 0.4f, 0.4f);
                    Require(sim.TargetX <= 0.6f && sim.CannonX <= 0.6f && sim.PreviousCannonX <= 0.6f);
                    sim.SetTargetX(-100f);
                    for (int i = 0; i < 20; i++) { sim.Step(0.02f); Require(sim.CannonX >= -0.6f && sim.CannonX <= 0.6f); }
                }
            });
            Check(passed, "Oversized cannon locks safely at the camera center instead of reversing limits", () =>
            {
                using (var f = new Fixture())
                {
                    var sim = f.Start(); sim.SetMovementBounds(1f, 3f, 5f, 5f); sim.SetTargetX(100f);
                    Require(sim.CannonMinX == 2f && sim.CannonMaxX == 2f && sim.CannonX == 2f && sim.TargetX == 2f);
                }
            });
            Check(passed, "Restart keeps camera movement bounds even when the camera is off center", () =>
            {
                using (var f = new Fixture())
                {
                    var sim = f.Start(); sim.SetMovementBounds(2f, 6f, 0.8f, 0.8f); sim.Start();
                    Require(Mathf.Approximately(sim.CannonX, 2.8f) && Mathf.Approximately(sim.PreviousCannonX, 2.8f) && Mathf.Approximately(sim.TargetX, 2.8f));
                }
            });
            Check(passed, "Camera viewport fits portrait, landscape and safe area from camera settings", () =>
            {
                var settings = ScriptableObject.CreateInstance<GameplayCameraSettings>();
                try
                {
                    Require(settings.GetViewport(900, 1600, new Rect(0, 0, 900, 1600)) == new Rect(0, 0, 1, 1));
                    settings.FitAspectRatio = true;
                    settings.UseSafeArea = true;
                    var landscape = settings.GetViewport(1600, 900, new Rect(0, 0, 1600, 900));
                    Require(Mathf.Approximately(landscape.width * 1600f / (landscape.height * 900f), 9f / 16f));
                    Require(Mathf.Approximately(landscape.center.x, 0.5f) && Mathf.Approximately(landscape.center.y, 0.5f));
                    var safe = settings.GetViewport(1000, 1600, new Rect(100, 50, 800, 1400));
                    Require(safe.xMin >= 0.1f && safe.yMin >= 50f / 1600f && safe.xMax <= 0.9f && safe.yMax <= 1450f / 1600f);
                }
                finally { UnityEngine.Object.DestroyImmediate(settings); }
            });
            Check(passed, "Camera fitting can be disabled and does not force the playfield aspect", () =>
            {
                var settings = ScriptableObject.CreateInstance<GameplayCameraSettings>();
                try
                {
                    Require(!settings.FitAspectRatio && !settings.UseSafeArea);
                    Require(settings.GetViewport(1242, 2688, new Rect(0, 60, 1242, 2560)) == new Rect(0, 0, 1, 1));
                    Require(settings.GetViewport(1600, 900, new Rect(10, 10, 800, 800)) == new Rect(0, 0, 1, 1));
                    Require(settings.GetViewport(0, 0, default) == new Rect(0, 0, 1, 1));
                }
                finally { UnityEngine.Object.DestroyImmediate(settings); }
            });
            Check(passed, "Authored cannon height drives the muzzle and survives restart without changing settings", () =>
            {
                using (var f = new Fixture())
                {
                    var sim = f.Start();
                    sim.SetSceneLayout(5f, 3f);
                    sim.Step(0.02f);
                    Require(Mathf.Approximately(sim.Projectiles[0].PreviousPosition.y, 5f + f.Cannon.MuzzleOffsets[0].y));
                    Require(f.Cannon.CenterY == -10f && f.Battle.FloorY == 1.08f);
                    sim.Start();
                    Require(sim.CannonY == 5f && sim.FloorY == 3f);
                }
            });
            Check(passed, "Balls bounce at the authored ground height and contact the authored cannon height", () =>
            {
                using (var f = new Fixture())
                {
                    f.Add(0, new Vector2(0f, 3.2f));
                    var sim = f.Start();
                    sim.SetSceneLayout(5f, 3f);
                    sim.Balls[0].Velocity = Vector2.down;
                    sim.Step(0.02f);
                    Require(Mathf.Approximately(sim.Balls[0].Position.y, 3f + sim.Balls[0].Radius) && sim.Balls[0].Velocity.y > 0f);
                    sim.Balls[0].Position = new Vector2(0f, 5.04f);
                    sim.Balls[0].Velocity = Vector2.zero;
                    sim.Step(0.02f);
                    Require(sim.Status == BattleStatus.Lost);
                }
            });
            Check(passed, "Side entry stays horizontal, pauses spawning, then starts normal downward flight", () =>
            {
                using (var f = new Fixture())
                {
                    f.Battle.SideEntryEnabled = true;
                    f.Battle.SideEntrySpeed = 1.5f;
                    f.Battle.SpawnInterval = 0.05f;
                    f.Battle.Waves[0].Time = 0f;
                    f.Battle.Waves[0].PositionFromTop = new Vector2(-3f, 3f);
                    var sim = new BattleSimulation(f.Battle, f.Cannon, f.Projectile);
                    sim.Start();
                    var generator = sim.Balls[0];
                    var start = generator.Position;
                    Require(generator.IsEntering && start.x + generator.Radius < -f.Battle.Width * 0.5f);
                    sim.Step(0.02f);
                    Require(generator.Position.x > start.x && generator.Position.y == start.y && generator.SpawnClock == 0f && sim.Balls.Count == 1);
                    var beforePause = generator.Position;
                    float elapsedBeforePause = sim.Elapsed;
                    sim.Pause(); sim.Step(1f);
                    Require(generator.IsEntering && generator.Position == beforePause && sim.Elapsed == elapsedBeforePause);
                    sim.Resume();
                    for (int i = 0; i < 200 && generator.IsEntering; i++) sim.Step(0.02f);
                    Require(!generator.IsEntering && generator.Velocity.y < 0f);
                    sim.Step(0.02f);
                    Require(generator.Position.y < start.y);
                    sim.Start();
                    Require(sim.Balls.Count == 1 && sim.Balls[0].IsEntering && sim.Balls[0].Position == start);
                }
            });
            Check(passed, "Initial balls enter from both sides and cannot merge while entering", () =>
            {
                using (var f = new Fixture())
                {
                    f.Battle.SideEntryEnabled = true;
                    f.Tiers[0].VisualScale = 3f;
                    f.Add(0, new Vector2(-2f, 9f));
                    f.Add(0, new Vector2(2f, 9f));
                    var sim = new BattleSimulation(f.Battle, f.Cannon, f.Projectile);
                    sim.Start();
                    float halfVisual = f.Tiers[0].VisualDiameter * f.Tiers[0].VisualScale * 0.5f;
                    Require(sim.Balls[0].Position.x + halfVisual < -f.Battle.Width * 0.5f && sim.Balls[1].Position.x - halfVisual > f.Battle.Width * 0.5f);
                    sim.Balls[1].Position = sim.Balls[0].Position;
                    sim.Step(0.02f);
                    Require(sim.Balls.Count == 2 && sim.MergeCount == 0);
                }
            });
            Check(passed, "Damaged equal tiers merge into full-health double tier", () =>
            {
                using (var f = new Fixture())
                {
                    f.Add(0, new Vector2(2f, 9f)); f.Add(0, new Vector2(2.1f, 9f));
                    var sim = f.Start();
                    sim.Balls[0].Health = 3; sim.Balls[1].Health = 5;
                    sim.Step(0.02f);
                    Require(sim.Balls.Count == 1 && sim.Balls[0].Tier.Nominal == 16 && sim.Balls[0].Health == 16 && sim.MergeCount == 1 && sim.Coins == 0);
                }
            });
            Check(passed, "2048 overlap without merging or collision impulses", () =>
            {
                using (var f = new Fixture())
                {
                    f.Add(3, new Vector2(2f, 9f)); f.Add(3, new Vector2(2f, 9f));
                    var sim = f.Start();
                    sim.Balls[0].Velocity = Vector2.right; sim.Balls[1].Velocity = Vector2.left;
                    sim.Step(0.02f);
                    Require(sim.Balls.Count == 2 && sim.MergeCount == 0 && sim.Balls[0].Velocity == Vector2.right && sim.Balls[1].Velocity == Vector2.left);
                }
            });
            Check(passed, "Different tiers pass through", () =>
            {
                using (var f = new Fixture())
                {
                    f.Add(0, new Vector2(2f, 9f)); f.Add(1, new Vector2(2f, 9f));
                    var sim = f.Start(); sim.Step(0.02f);
                    Require(sim.Balls.Count == 2 && sim.MergeCount == 0);
                }
            });
            Check(passed, "Merge radius is independent from collision radius and artwork", () =>
            {
                using (var f = new Fixture())
                {
                    f.Tiers[0].MergeRadius = 0.1f;
                    f.Tiers[0].VisualScale = 4f;
                    f.Add(0, new Vector2(2f, 9f)); f.Add(0, new Vector2(2.3f, 9f));
                    var sim = f.Start(); sim.Step(0.02f);
                    Require(sim.Balls.Count == 2);
                    f.Tiers[0].MergeRadius = 0.2f;
                    sim.Step(0.02f);
                    Require(sim.Balls.Count == 1);
                }
            });
            Check(passed, "Chain merges consume each parent once", () =>
            {
                using (var f = new Fixture())
                {
                    for (int i = 0; i < 4; i++) f.Add(0, new Vector2(2f, 9f));
                    var sim = f.Start(); sim.Step(0.02f);
                    Require(sim.Balls.Count == 1 && sim.Balls[0].Health == 32 && sim.MergeCount == 3);
                }
            });
            Check(passed, "Walls preserve each velocity component", () =>
            {
                using (var f = new Fixture())
                {
                    f.Battle.Waves[0].Time = 0f;
                    var sim = f.Start(); var ball = sim.Balls[0];
                    ball.Position = new Vector2(4f, f.Battle.Height - 0.7f); ball.Velocity = new Vector2(2f, 7.2f);
                    sim.Step(0.02f);
                    Require(ball.Velocity == new Vector2(-2f, -7.2f));
                }
            });
            Check(passed, "Spawn limit keeps clock and resumes immediately after space opens", () =>
            {
                using (var f = new Fixture())
                {
                    f.Battle.Waves[0].Time = 0f; f.Battle.SpawnObjectLimit = 1;
                    var sim = f.Start(); var gen = sim.Balls[0]; gen.SpawnClock = 3f;
                    sim.Step(0.02f);
                    Require(sim.Balls.Count == 1 && gen.SpawnClock > 3f);
                    f.Battle.SpawnObjectLimit = 2;
                    sim.Step(0.02f);
                    Require(sim.Balls.Count == 2 && gen.SpawnClock == 0f);
                }
            });
            Check(passed, "Swept projectile hits nearest ball once without splitting", () =>
            {
                using (var f = new Fixture())
                {
                    f.Cannon.CenterY = 1.35f; f.Projectile.Speed = 1000f;
                    f.Cannon.MuzzleOffsets = new[] { Vector2.zero }; f.Cannon.Damage = 8;
                    f.Add(0, new Vector2(0f, 5f)); f.Add(1, new Vector2(0f, 8f));
                    var sim = f.Start(); sim.Step(0.02f);
                    Require(sim.Balls.Count == 1 && sim.Balls[0].Health == 16 && sim.Coins == 2 && sim.Projectiles.Count == 0);
                }
            });
            Check(passed, "Fractional projectile damage preserves health and reports the exact hit amount", () =>
            {
                using (var f = new Fixture())
                {
                    f.Cannon.CenterY = 1.35f; f.Projectile.Speed = 1000f;
                    f.Cannon.MuzzleOffsets = new[] { Vector2.zero }; f.Cannon.Damage = 1.5f;
                    f.Add(0, new Vector2(0f, 5f));
                    var sim = f.Start();
                    float damage = 0f; int hits = 0;
                    sim.BallHit += (ball, amount) => { damage = amount; hits++; };
                    sim.Step(0.02f);
                    Require(hits == 1 && Mathf.Approximately(damage, 1.5f) && Mathf.Approximately(sim.Balls[0].Health, 6.5f) && sim.Coins == 0);
                }
            });
            Check(passed, "Lethal fractional damage reports health lost and grants the kill only once", () =>
            {
                using (var f = new Fixture())
                {
                    f.Cannon.CenterY = 1.35f; f.Projectile.Speed = 1000f;
                    f.Cannon.MuzzleOffsets = new[] { Vector2.zero }; f.Cannon.Damage = 12.5f;
                    f.Add(0, new Vector2(0f, 5f));
                    var sim = f.Start();
                    float damage = 0f; int hits = 0;
                    sim.BallHit += (ball, amount) => { damage = amount; hits++; Require(ball.Health == 0f); };
                    for (int i = 0; i < 10; i++) sim.Step(0.02f);
                    Require(hits == 1 && Mathf.Approximately(damage, 8f) && sim.Balls.Count == 0 && sim.Coins == 2);
                }
            });
            Check(passed, "Empty field waits for future generator waves", () =>
            {
                using (var f = new Fixture())
                {
                    var sim = f.Start(); sim.Step(0.02f);
                    Require(sim.Status == BattleStatus.Playing && sim.SpawnedWaves == 0);
                }
            });
            Check(passed, "Victory reports reward once; restart clears all progress", () =>
            {
                using (var f = new Fixture())
                {
                    f.Cannon.CenterY = 1.35f; f.Projectile.Speed = 1000f; f.Cannon.Damage = 999;
                    f.Cannon.MuzzleOffsets = new[] { Vector2.zero };
                    f.Battle.Waves[0].Time = 0f; f.Battle.Waves[0].PositionFromTop = new Vector2(0f, 5f);
                    var sim = f.Start(); int completed = 0; sim.Completed += _ => completed++;
                    sim.Step(0.02f); sim.Step(0.02f);
                    Require(sim.Status == BattleStatus.Won && sim.Coins == 15 && completed == 1);
                    sim.Start();
                    Require(sim.Status == BattleStatus.Playing && sim.Elapsed == 0f && sim.Coins == 0 && sim.MergeCount == 0 && sim.Projectiles.Count == 0 && sim.Balls.Count == 1);
                }
            });
            Check(passed, "Contact loses immediately, before a fatal projectile can rescue the cannon", () =>
            {
                using (var f = new Fixture())
                {
                    f.Cannon.CenterY = 1.35f; f.Cannon.Damage = 999; f.Projectile.Speed = 1000f;
                    f.Add(0, new Vector2(0f, 1.39f));
                    var sim = f.Start(); sim.Step(0.02f);
                    Require(sim.Status == BattleStatus.Lost && sim.Coins == 0);
                }
            });
            Check(passed, "Invincibility ignores contact but keeps shooting and rewards; can be toggled live", () =>
            {
                using (var f = new Fixture())
                {
                    f.Cannon.CenterY = 1.35f;
                    f.Cannon.Damage = 999;
                    f.Cannon.MuzzleOffsets = new[] { Vector2.zero };
                    f.Projectile.Speed = 1000f;
                    f.Battle.CannonInvincible = true;
                    f.Add(0, new Vector2(0f, 1.39f));
                    var sim = f.Start(); sim.Step(0.02f);
                    Require(sim.Status == BattleStatus.Playing && sim.Coins == 2 && sim.Balls.Count == 0);
                    sim.Start();
                    f.Battle.CannonInvincible = false;
                    sim.Step(0.02f);
                    Require(sim.Status == BattleStatus.Lost);
                }
            });
            Check(passed, "Pause freezes simulation; changing combat stats leaves SO unchanged", () =>
            {
                using (var f = new Fixture())
                {
                    var sim = f.Start(); sim.Pause(); sim.Step(0.02f);
                    Require(sim.Elapsed == 0f && sim.Projectiles.Count == 0);
                    sim.SetCombatStats(0.05f, 10);
                    Require(f.Cannon.Damage == 1 && Mathf.Approximately(f.Cannon.FireInterval, 0.105f));
                    sim.Resume(); sim.Step(0.02f);
                    Require(sim.Projectiles.Count == 1 && sim.Projectiles[0].Damage == 10);
                }
            });
            Check(passed, "Single centered projectile follows visual muzzle scale and offset", () =>
            {
                using (var f = new Fixture())
                {
                    var sim = f.Start();
                    sim.SetMuzzleTransform(new Vector2(2f, 2f), new Vector2(0.1f, 0.25f));
                    sim.Step(0.02f);
                    Require(sim.Projectiles.Count == 1);
                    var origin = sim.Projectiles[0].PreviousPosition;
                    Require(Mathf.Approximately(origin.x, 0.1f));
                    Require(Mathf.Approximately(origin.y, f.Cannon.CenterY + 0.25f + 0.3375f * 2f));
                    Require(f.Cannon.HitRadius == 0.27f && f.Cannon.Damage == 1);
                }
            });
            Check(passed, "30 and 60 FPS run the same fixed-step simulation", () =>
            {
                using (var f = new Fixture())
                {
                    f.Battle.Waves[0].Time = 0f;
                    var a = f.Start(); var b = f.Start();
                    RunFrames(a, 30, 15f); RunFrames(b, 60, 15f);
                    Require(Mathf.Abs(a.Elapsed - b.Elapsed) < 0.0001f && a.Balls.Count == b.Balls.Count && a.Projectiles.Count == b.Projectiles.Count && a.MergeCount == b.MergeCount);
                    for (int i = 0; i < a.Balls.Count; i++) Require((a.Balls[i].Position - b.Balls[i].Position).sqrMagnitude < 0.000001f);
                }
            });
            return "MERGE_BLAST_CHECKS_OK: " + passed.Count + " checks\n" + string.Join("\n", passed);
        }

        private static void RunFrames(BattleSimulation sim, int fps, float seconds)
        {
            double accumulator = 0d;
            for (int i = 0; i < fps * seconds; i++)
            {
                accumulator += 1d / fps;
                while (accumulator + 0.000000001d >= 0.02d)
                {
                    sim.Step(0.02f);
                    accumulator -= 0.02d;
                }
            }
        }

        private static void Check(List<string> passed, string name, Action check)
        {
            try { check(); passed.Add("PASS " + name); }
            catch (Exception exception) { throw new InvalidOperationException("FAIL " + name, exception); }
        }

        private static void Require(bool condition)
        {
            if (!condition) throw new InvalidOperationException("Expected gameplay behavior was not observed.");
        }
    }
}
#endif
