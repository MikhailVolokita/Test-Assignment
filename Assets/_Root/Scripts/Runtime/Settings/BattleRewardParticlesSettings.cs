using AssetKits.ParticleImage;
using DG.Tweening;
using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Battle Reward Particles", fileName = "BattleRewardParticlesSettings")]
    public sealed class BattleRewardParticlesSettings : ScriptableObject
    {
        public ParticleImage ParticlePrefab;
        public Texture2D CoinsTexture;
        public Texture2D GemsTexture;
        [Header("Timing")]
        [Min(0f)] public float DelayBeforeFlight = 0.55f;
        [Min(0.01f)] public float FlightDuration = 0.65f;
        public Ease FlightEase = Ease.InCubic;
        [Header("Appearance")]
        [Min(1f)] public float ParticleSize = 65f;
        [Min(0.01f)] public float CoinsScaleMultiplier = 1.5f;
        [Min(0.01f)] public float GemsScaleMultiplier = 1f;
        [Min(0f)] public float ScatterRadius = 18f;
        [Tooltip("Scatter speed in UI units per second.")]
        [Min(0f)] public float ScatterSpeed = 45f;
        [Header("Pool")]
        [Min(1)] public int MaxParticlesPerReward = 6;
        [Min(0)] public int PrewarmBursts = 8;
    }
}
