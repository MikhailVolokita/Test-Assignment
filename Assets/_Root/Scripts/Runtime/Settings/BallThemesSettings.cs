using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Ball Themes", fileName = "BallThemesSettings")]
    public sealed class BallThemesSettings : ScriptableObject
    {
        [Serializable]
        public sealed class BallAppearance
        {
            [Min(1)] public int Nominal = 2;
            [InspectorName("Normal Sprite")]
            public Sprite Sprite;
            public Sprite SpikedSprite;
            public Color Tint = Color.white;
        }

        [Serializable]
        public sealed class Theme
        {
            public string Name = "New theme";
            public List<BallAppearance> Balls = new List<BallAppearance>();

            public void Resolve(BallTierSettings tier, out Sprite sprite, out Color tint)
            {
                sprite = tier.Sprite;
                tint = tier.Tint;
                if (Balls == null) return;
                foreach (var appearance in Balls)
                {
                    if (appearance == null || appearance.Nominal != tier.Nominal) continue;
                    // An unfinished theme keeps the original appearance for every empty slot.
                    if (appearance.Sprite != null)
                    {
                        sprite = appearance.Sprite;
                        tint = appearance.Tint;
                    }
                    return;
                }
            }

            public void ResolveSpiked(int nominal, Sprite fallbackSprite, Color fallbackTint, out Sprite sprite, out Color tint)
            {
                sprite = fallbackSprite;
                tint = fallbackTint;
                if (Balls == null) return;
                foreach (var appearance in Balls)
                {
                    if (appearance == null || appearance.Nominal != nominal) continue;
                    if (appearance.SpikedSprite != null)
                    {
                        sprite = appearance.SpikedSprite;
                        tint = appearance.Tint;
                    }
                    return;
                }
            }
        }

        [Tooltip("One theme contains both normal and spiked appearances for every color tier. Switching themes replaces the complete set.")]
        public List<Theme> Themes = new List<Theme>();
        [Tooltip("1-based theme number used when the game starts. Debug switching affects the current run only.")]
        [Min(1)] public int DefaultThemeNumber = 1;

        public int GetThemeIndex(int themeNumber)
        {
            if (Themes == null || Themes.Count == 0) return -1;
            return Mathf.Clamp(Mathf.Max(1, themeNumber) - 1, 0, Themes.Count - 1);
        }

        public Theme GetTheme(int themeNumber)
        {
            int index = GetThemeIndex(themeNumber);
            return index >= 0 ? Themes[index] : null;
        }
    }
}
