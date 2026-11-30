using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeBlast
{
    public enum UpgradeType { Cannon, Projectile, Income }

    [CreateAssetMenu(menuName = "Merge Blast/Upgrade Track", fileName = "UpgradeTrackSettings")]
    public sealed class UpgradeTrackSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Level
        {
            [Tooltip("Cost to buy the next level. Ignored on the final entry.")]
            [Min(0)] public int Price;
            [Tooltip("Shots per minute for Cannon, damage for Projectile, reward multiplier for Income.")]
            [Min(0.01f)] public float Value = 1f;
            public Sprite Icon;
            public CannonSkinsSettings.Skin CannonIcon;
        }

        public UpgradeType Type;
        public string Title;
        public List<Level> Levels = new List<Level>();
        public int LevelCount => Levels != null ? Levels.Count : 0;
        public Level GetLevel(int number) => LevelCount > 0 ? Levels[Mathf.Clamp(number - 1, 0, LevelCount - 1)] : null;
    }
}
