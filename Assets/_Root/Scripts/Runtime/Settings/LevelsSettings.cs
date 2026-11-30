using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Levels", fileName = "LevelsSettings")]
    public sealed class LevelsSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Level
        {
            public string Name;
            public Sprite Background;
            public Sprite Ground;
            public Sprite LevelIcon;
            public Sprite BallIcon;
        }

        [Serializable]
        public sealed class GameplayLevel
        {
            [Tooltip("Optional menu title. Empty uses the current visual theme's name.")]
            public string Name;
            [Tooltip("Optional Character sprite in the lobby. Empty uses the current visual theme's Level Icon.")]
            public Sprite LevelIcon;
            [Tooltip("Spawner icon shown by Character's child Images in the lobby.")]
            public Sprite BallIcon;
            [Tooltip("Spawn the next scheduled arrival early when no spawners or normal balls remain. The remaining schedule shifts with it, so the next cooldown starts from that arrival. The first arrival still respects Time.")]
            public bool SpawnNextWhenFieldCleared;
            public List<BattleSettings.GeneratorWave> Spawners = new List<BattleSettings.GeneratorWave>();
            public List<BattleSettings.InitialBall> InitialBalls = new List<BattleSettings.InitialBall>();
        }

        [Header("Gameplay levels")]
        [Tooltip("Each entry defines one battle. Spawners can have different tiers, counts, health and arrival times.")]
        public List<GameplayLevel> GameplayLevels = new List<GameplayLevel>();
        public bool LoopGameplayLevels = true;

        [Header("Visual themes")]
        [Tooltip("Background, ground and location icon cycle independently of the gameplay levels.")]
        [InspectorName("Visual Themes")]
        public List<Level> Levels = new List<Level>();

        [Tooltip("Repeat the background list when the level number exceeds its length. Otherwise keep the last entry.")]
        public bool LoopBackgrounds = true;

        [Header("Debug - live background preview")]
        [Tooltip("Preview the background and ground together, without restarting or changing the current battle. Scene transforms and renderer sizes are preserved.")]
        public bool OverrideBackground;

        [Min(1)] public int DebugLevelNumber = 1;

        public int GetLevelIndex(int levelNumber)
        {
            if (Levels == null || Levels.Count == 0) return -1;
            int index = Mathf.Max(1, levelNumber) - 1;
            return LoopBackgrounds ? index % Levels.Count : Mathf.Min(index, Levels.Count - 1);
        }

        public Level GetLevel(int levelNumber)
        {
            int index = GetLevelIndex(levelNumber);
            return index >= 0 ? Levels[index] : null;
        }

        public Level GetDisplayedLevel(int currentLevelNumber) => GetLevel(OverrideBackground ? DebugLevelNumber : currentLevelNumber);

        public GameplayLevel GetGameplayLevel(int levelNumber)
        {
            if (GameplayLevels == null || GameplayLevels.Count == 0) return null;
            int index = Mathf.Max(1, levelNumber) - 1;
            return GameplayLevels[LoopGameplayLevels ? index % GameplayLevels.Count : Mathf.Min(index, GameplayLevels.Count - 1)];
        }
    }
}
