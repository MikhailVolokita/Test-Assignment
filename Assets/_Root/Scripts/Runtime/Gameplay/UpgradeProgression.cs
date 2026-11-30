using System;

namespace MergeBlast
{
    // Session progress: buying upgrades never mutates shared ScriptableObjects.
    public sealed class UpgradeProgression
    {
        public event Action Changed;
        public event Action<UpgradeType, int, int> Purchased;
        private readonly UpgradesSettings settings;
        private readonly int[] levels = { 1, 1, 1 };
        public int Coins { get; private set; }
        public int Gems { get; private set; }
        public int LevelNumber { get; private set; } = 1;

        public UpgradeProgression(UpgradesSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Coins = Math.Max(0, settings.StartingCoins);
        }

        public int GetLevel(UpgradeType type) => levels[(int)type];
        public bool IsMaxLevel(UpgradeType type) => GetLevel(type) >= (settings.GetTrack(type)?.LevelCount ?? 0);
        public bool CanPurchase(UpgradeType type)
        {
            var level = settings.GetTrack(type)?.GetLevel(GetLevel(type));
            return !IsMaxLevel(type) && level != null && level.Price >= 0 && Coins >= level.Price;
        }

        public bool TryPurchase(UpgradeType type)
        {
            if (!CanPurchase(type)) return false;
            int previous = GetLevel(type);
            Coins -= settings.GetTrack(type).GetLevel(previous).Price;
            levels[(int)type]++;
            Purchased?.Invoke(type, previous, previous + 1);
            Changed?.Invoke();
            return true;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Coins = (int)Math.Min(int.MaxValue, (long)Coins + amount);
            Changed?.Invoke();
        }

        public int CompleteBattle(BattleResult result)
        {
            float multiplier = settings.Income?.GetLevel(GetLevel(UpgradeType.Income))?.Value ?? 1f;
            double reward = Math.Max(0, result.Coins) * (double)Math.Max(0f, multiplier);
            int coins = (int)Math.Min(int.MaxValue, Math.Round(reward, MidpointRounding.AwayFromZero));
            if (result.Won && LevelNumber < int.MaxValue) LevelNumber++;
            Coins = (int)Math.Min(int.MaxValue, (long)Coins + coins);
            Gems = (int)Math.Min(int.MaxValue, (long)Gems + Math.Max(0, result.Gems));
            Changed?.Invoke();
            return coins;
        }
    }
}
