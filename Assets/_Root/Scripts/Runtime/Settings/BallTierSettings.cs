using UnityEngine;
using DamageNumbersPro;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Ball Tier", fileName = "BallTier")]
    public sealed class BallTierSettings : ScriptableObject
    {
        [Min(1)] public int Nominal = 8;
        public Sprite Sprite;
        public Color Tint = Color.white;
        [Tooltip("Damage Numbers Pro prefab for this ball tier. Empty uses the Ball prefab's default.")]
        public DamageNumber DamageNumberPrefab;
        [Tooltip("World-space diameter before Visual Scale. Sprite pixel dimensions do not affect gameplay.")]
        [Min(0.05f)] public float VisualDiameter = 1.1f;
        [Min(0.05f)] public float VisualScale = 1f;
        [Tooltip("Used for walls and contact with the cannon, independently of the artwork.")]
        [Min(0.01f)] public float CollisionRadius = 0.55f;
        [Tooltip("Merge distance is the sum of the two balls' merge radii. Independent of visual scale.")]
        [Min(0f)] public float MergeRadius = 0.55f;
        [Min(0)] public int KillReward = 2;
    }
}
