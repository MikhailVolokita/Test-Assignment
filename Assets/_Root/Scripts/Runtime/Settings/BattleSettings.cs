using System;
using System.Collections.Generic;
using UnityEngine;
using DamageNumbersPro;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Battle", fileName = "BattleSettings")]
    public sealed class BattleSettings : ScriptableObject
    {
        [Serializable]
        public sealed class GeneratorWave
        {
            [Tooltip("Color/type of this spawner. Empty uses the legacy generator appearance.")]
            public BallTierSettings Tier;
            [Tooltip("Normal ball produced by this spawner. Empty uses Tier, then the global Spawn Tier.")]
            public BallTierSettings SpawnTier;
            [Min(1)] public int Count = 1;
            [Min(0f)] public float Time;
            [Tooltip("Seconds between spawners in this entry when Count is greater than one. A level can advance early when the field is cleared, then restart this cooldown from that arrival.")]
            [Min(0f)] public float Spacing = 3f;
            [Min(1)] public int Health = 100;
            [Tooltip("X measured from field center, Y measured down from field top, in world units.")]
            public Vector2 PositionFromTop = new Vector2(-3.0375f, 2.025f);
            public Vector2 Velocity = new Vector2(2f, -7.2f);
        }

        [Serializable]
        public sealed class InitialBall
        {
            public BallTierSettings Tier;
            public Vector2 PositionFromTop;
            public Vector2 Direction = Vector2.down;
        }

        public MergeRecipeSettings MergeRecipes;
        public BattleRewardsSettings Rewards;
        public List<BallTierSettings> BallTiers = new List<BallTierSettings>();
        [Header("Fallback battle (used without gameplay levels)")]
        public List<GeneratorWave> Waves = new List<GeneratorWave>();
        public List<InitialBall> InitialBalls = new List<InitialBall>();
        [Header("Side entry")]
        [Tooltip("Waves and initial balls slide horizontally from outside the field before starting their normal flight. Position From Top X chooses the side and the end point; Y stays fixed during entry.")]
        public bool SideEntryEnabled = true;
        [Tooltip("Horizontal entry speed in world units per second. Independent of normal flight speed.")]
        [Min(0.01f)] public float SideEntrySpeed = 1.5f;
        [Header("Level setups and visual themes")]
        public LevelsSettings Levels;
        [Header("Ball appearance themes")]
        public BallThemesSettings BallThemes;
        [Header("Field")]
        [Min(2f)] public float Width = 9f;
        [Min(4f)] public float Height = 16f;
        [Min(0f)] public float FloorY = 1.08f;
        public Color BackgroundColor = new Color(0.075f, 0.12f, 0.2f);
        public Color FloorColor = new Color(0.16f, 0.24f, 0.34f);
        [Header("Rendering")]
        [Tooltip("Target rendering FPS on Android and iOS. Applied when the battle controller starts. Actual FPS depends on the device and display refresh rate; simulation Step Duration is independent.")]
        [Min(1)] public int MobileTargetFrameRate = 60;
        [Header("Simulation")]
        [Min(0.005f)] public float StepDuration = 0.02f;
        [Min(0.01f)] public float BallSpeed = 3.375f;
        [Min(0f)] public float BallSpeedMultiplier = 1f;
        [Min(1)] public int SpawnObjectLimit = 18;
        public int RandomSeed = 173;
        [Header("Debug")]
        public DebugOverlaySettings DebugOverlay;
        [Tooltip("Ignore contact with the cannon. Shooting, merging, rewards, and victory keep working. Can be toggled during Play Mode.")]
        public bool CannonInvincible;
        [Header("Generator")]
        public Sprite GeneratorSprite;
        public DamageNumber GeneratorDamageNumberPrefab;
        public Color GeneratorTint = new Color(0.9f, 0.26f, 0.43f);
        [Tooltip("Fallback visual tier when a spawner entry has no Tier (2–2048). Does not affect HP or spawning.")]
        [Min(1)] public int GeneratorAppearanceNominal = 1024;
        [Min(0.01f)] public float GeneratorRadius = 0.675f;
        [Min(0.05f)] public float GeneratorVisualScale = 1f;
        [Min(0.05f)] public float SpawnInterval = 2.5f;
        public BallTierSettings SpawnTier;
        [Min(0f)] public float SpawnOffset = 0.405f;
        [Min(0)] public int GeneratorKillReward = 15;

        public IReadOnlyList<GeneratorWave> GetWaves(int levelNumber) => Levels != null && Levels.GetGameplayLevel(levelNumber) != null
            ? Levels.GetGameplayLevel(levelNumber).Spawners : Waves;

        public IReadOnlyList<InitialBall> GetInitialBalls(int levelNumber) => Levels != null && Levels.GetGameplayLevel(levelNumber) != null
            ? Levels.GetGameplayLevel(levelNumber).InitialBalls : InitialBalls;

        public BallTierSettings GetSpawnTier(GeneratorWave wave) => wave.SpawnTier != null ? wave.SpawnTier : wave.Tier != null ? wave.Tier : SpawnTier;

        public string GetValidationError(CannonSettings cannon, ProjectileSettings projectile)
        {
            if (cannon == null || projectile == null) return "Cannon and Projectile settings are required.";
            if (MergeRecipes == null) return "Merge Recipes settings are required.";
            if (StepDuration <= 0f || StepDuration > 0.025f) return "Step Duration must be in (0, 0.025].";
            if (SideEntryEnabled && SideEntrySpeed <= 0f) return "Side Entry Speed must be positive.";
            if (Width <= 0f || Height <= FloorY + GeneratorRadius * 2f) return "The playfield is too small.";
            if (cannon.FireInterval <= 0f || projectile.Speed <= 0f || SpawnInterval <= 0f) return "Intervals and projectile speed must be positive.";
            if (cannon.MuzzleOffsets == null || cannon.MuzzleOffsets.Length == 0) return "At least one muzzle offset is required.";
            var nominals = new HashSet<int>();
            foreach (var tier in BallTiers)
            {
                if (tier == null || tier.Nominal < 1 || !nominals.Add(tier.Nominal)) return "Ball Tiers must be non-null with unique positive nominals.";
                if (tier.CollisionRadius <= 0f || tier.MergeRadius < 0f || tier.CollisionRadius * 2f >= Mathf.Min(Width, Height - FloorY))
                    return "A ball radius does not fit inside the field.";
            }
            if (SpawnTier != null && !BallTiers.Contains(SpawnTier)) return "Spawn Tier must be in the Ball Tiers catalog.";
            if (Levels != null && Levels.GameplayLevels != null && Levels.GameplayLevels.Count > 0)
            {
                for (int i = 0; i < Levels.GameplayLevels.Count; i++)
                {
                    var level = Levels.GameplayLevels[i];
                    if (level == null) return "Gameplay levels must not be null.";
                    var error = ValidateLevel(level.Spawners, level.InitialBalls);
                    if (error != null) return "Level " + (i + 1) + ": " + error;
                }
            }
            else
            {
                var error = ValidateLevel(Waves, InitialBalls);
                if (error != null) return error;
            }
            var ingredients = new HashSet<BallTierSettings>();
            foreach (var recipe in MergeRecipes.Recipes)
            {
                if (recipe == null || recipe.Ingredient == null || recipe.Result == null || !ingredients.Add(recipe.Ingredient))
                    return "Merge recipes must have one unique ingredient and one result.";
                if (!BallTiers.Contains(recipe.Ingredient) || !BallTiers.Contains(recipe.Result) || recipe.Result.Nominal != recipe.Ingredient.Nominal * 2)
                    return "A merge recipe must reference catalog tiers and double the nominal.";
            }
            return null;
        }

        private string ValidateLevel(IReadOnlyList<GeneratorWave> waves, IReadOnlyList<InitialBall> initialBalls)
        {
            if (waves == null || waves.Count == 0) return "Configure at least one spawner entry.";
            foreach (var wave in waves)
            {
                if (wave == null || wave.Health < 1 || wave.Count < 1 || wave.Time < 0f || wave.Spacing < 0f)
                    return "Spawners need positive health/count and non-negative time/spacing.";
                if (wave.Tier != null && !BallTiers.Contains(wave.Tier)) return "Spawner Tier must be in the Ball Tiers catalog.";
                if (!BallTiers.Contains(GetSpawnTier(wave))) return "Spawner Spawn Tier must be in the Ball Tiers catalog.";
            }
            if (initialBalls != null) foreach (var initial in initialBalls)
                if (initial == null || initial.Tier == null || !BallTiers.Contains(initial.Tier)) return "Every Initial Ball needs a catalog tier.";
            return null;
        }
    }
}
