using System;
using UnityEngine;

namespace MergeBlast
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] private BattleController battle;
        [SerializeField] private LobbyWindow lobby;
        [SerializeField] private WindowFactory windows;
        [SerializeField] private UpgradesSettings upgrades;
        [SerializeField] private ResultWindow defeat;
        [SerializeField] private ResultWindow victory;
        [SerializeField] private BattleRewardParticles battleRewards;
        public event Action Changed;
        public event Action<UpgradeType, int, int> UpgradePurchased;
        public UpgradesSettings Upgrades => upgrades;
        public LevelsSettings Levels => battle != null ? battle.Settings.Levels : null;
        public int Coins => progress != null ? progress.Coins : upgrades != null ? upgrades.StartingCoins : 0;
        public int Gems => progress != null ? progress.Gems : 0;
        public bool IsResultVisible => rewardPending;
        public int LevelNumber => progress != null ? progress.LevelNumber : 1;
        public bool IsLobbyVisible => lobby != null && lobby.gameObject.activeSelf;
        public bool IsBattleRewardsVisible => battleRewards != null && battleRewards.gameObject.activeSelf;
        public bool AreUpgradesUnlocked { get; private set; }
        public int LastReward { get; private set; }
        private UpgradeProgression progress;
        private bool battleActive;
        private bool rewardPending;
        private int coinsBeforeReward;
        private int gemsBeforeReward;

        private void Awake()
        {
            if (upgrades == null || battle == null || (lobby == null && windows == null))
            {
                Debug.LogError("GameSession: assign battle, lobby and upgrades settings.", this);
                enabled = false;
                return;
            }
            progress = new UpgradeProgression(upgrades);
            progress.Changed += OnProgressChanged;
            progress.Purchased += OnPurchased;
            battle.BattleCompleted += OnBattleCompleted;
        }

        private void Start()
        {
            if (progress == null) return;
            if (windows != null)
            {
                lobby = windows.GetOrCreate<LobbyWindow>("Lobby");
                defeat = windows.GetOrCreate<ResultWindow>("Result_Defeat");
                victory = windows.GetOrCreate<ResultWindow>("Result_Victory");
                battleRewards = windows.GetOrCreate<BattleRewardParticles>("BattleRewardsHUD");
            }
            if (battleRewards != null) battleRewards.gameObject.SetActive(false);
            if (defeat != null) defeat.Hide();
            if (victory != null) victory.Hide();
            lobby.Bind(this);
            ApplyUpgrades();
            lobby.gameObject.SetActive(true);
            lobby.Refresh();
        }

        public int GetUpgradeLevel(UpgradeType type) => progress != null ? progress.GetLevel(type) : 1;
        public UpgradeTrackSettings.Level GetUpgrade(UpgradeType type) => upgrades != null ? upgrades.GetTrack(type)?.GetLevel(GetUpgradeLevel(type)) : null;
        public bool IsMaxLevel(UpgradeType type) => progress != null ? progress.IsMaxLevel(type) : upgrades == null || GetUpgradeLevel(type) >= (upgrades.GetTrack(type)?.LevelCount ?? 0);
        public bool CanPurchase(UpgradeType type) => AreUpgradesUnlocked && !IsMaxLevel(type) && GetUpgrade(type) != null && Coins >= GetUpgrade(type).Price;
        public bool TryPurchase(UpgradeType type) => AreUpgradesUnlocked && IsLobbyVisible && progress != null && progress.TryPurchase(type);
        public void AddDebugCoins() => progress?.AddCoins(1000);

        public void Play()
        {
            if (progress == null || battleActive || rewardPending) return;
            ApplyUpgrades();
            battleActive = true;
            lobby.gameObject.SetActive(false);
            if (battleRewards != null) battleRewards.BeginBattle(battle);
            battle.StartLevel(LevelNumber);
        }

        private void OnBattleCompleted(BattleResult result)
        {
            if (!battleActive) return;
            battleActive = false;
            AreUpgradesUnlocked = true;
            coinsBeforeReward = Coins;
            gemsBeforeReward = Gems;
            LastReward = progress.CompleteBattle(result);
            rewardPending = true;
            var window = result.Won ? victory : defeat;
            Action showResult = () =>
            {
                if (!rewardPending) return;
                if (window != null) window.Show(LastReward, Mathf.Max(0, result.Gems), ContinueToLobby);
                else ContinueToLobby();
            };
            if (battleRewards != null) battleRewards.CompleteBattle(showResult);
            else showResult();
        }

        public void ContinueToLobby()
        {
            if (!rewardPending) return;
            rewardPending = false;
            if (defeat != null) defeat.Hide();
            if (victory != null) victory.Hide();
            lobby.gameObject.SetActive(true);
            lobby.Refresh();
            lobby.PlayRewards(coinsBeforeReward, gemsBeforeReward);
        }

        private void OnPurchased(UpgradeType type, int previous, int current)
        {
            ApplyUpgrades();
            if (current % Mathf.Max(1, upgrades.EvolutionStep) == 0 && type != UpgradeType.Income) battle.PlayEvolutionFeedback();
            UpgradePurchased?.Invoke(type, previous, current);
        }

        private void OnProgressChanged() => Changed?.Invoke();
        private void ApplyUpgrades()
        {
            float shotsPerMinute = GetUpgrade(UpgradeType.Cannon)?.Value ?? 60f;
            float damage = Mathf.Max(0.01f, GetUpgrade(UpgradeType.Projectile)?.Value ?? 1f);
            battle.SetCombatStats(60f / Mathf.Max(0.01f, shotsPerMinute), damage);
            battle.SetUpgradeSkins(upgrades.GetSkinNumber(GetUpgradeLevel(UpgradeType.Cannon), battle.CannonSkins?.Skins.Count ?? 0),
                upgrades.GetSkinNumber(GetUpgradeLevel(UpgradeType.Projectile), battle.ProjectileSkins?.Skins.Count ?? 0));
        }

        private void OnDestroy()
        {
            if (battle != null) battle.BattleCompleted -= OnBattleCompleted;
            if (progress != null) { progress.Changed -= OnProgressChanged; progress.Purchased -= OnPurchased; }
        }
    }
}
