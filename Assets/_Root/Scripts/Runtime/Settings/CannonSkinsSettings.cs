using System;
using System.Collections.Generic;
using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Cannon Skins", fileName = "CannonSkinsSettings")]
    public sealed class CannonSkinsSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Skin
        {
            public string Name;
            public Sprite Barrel;
            public Sprite Base;
            public Sprite Wheel;
            public Color Tint = Color.white;
        }

        public List<Skin> Skins = new List<Skin>();

        public int GetSkinIndex(int number) => Skins == null || Skins.Count == 0 ? -1 : Mathf.Clamp(Mathf.Max(1, number) - 1, 0, Skins.Count - 1);
        public Skin GetSkin(int number)
        {
            int index = GetSkinIndex(number);
            return index >= 0 ? Skins[index] : null;
        }
    }
}
