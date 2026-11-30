using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Upgrades", fileName = "UpgradesSettings")]
    public sealed class UpgradesSettings : ScriptableObject
    {
        public UpgradeTrackSettings Cannon;
        public UpgradeTrackSettings Projectile;
        public UpgradeTrackSettings Income;
        [Min(0)] public int StartingCoins = 500;
        [Min(1)] public int EvolutionStep = 5;
        [Min(0.01f)] public float EvolutionDuration = 0.35f;

        public UpgradeTrackSettings GetTrack(UpgradeType type) => type == UpgradeType.Cannon ? Cannon : type == UpgradeType.Projectile ? Projectile : Income;
        public int GetSkinNumber(int level, int skinCount) => skinCount > 0 ? (Mathf.Max(1, level) / Mathf.Max(1, EvolutionStep)) % skinCount + 1 : 1;
        public int GetProgressSegments(int level) => level < EvolutionStep ? Mathf.Max(1, level) : level % Mathf.Max(1, EvolutionStep) + 1;
    }
}
