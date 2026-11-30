using UnityEngine;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Battle Rewards", fileName = "BattleRewardsSettings")]
    public sealed class BattleRewardsSettings : ScriptableObject
    {
        [Min(0)] public int EnemyGems = 1;
        [Min(0)] public int GeneratorGems = 5;
        [Min(0)] public int VictoryGems = 50;
    }
}
