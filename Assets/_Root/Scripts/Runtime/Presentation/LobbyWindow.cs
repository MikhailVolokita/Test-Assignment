using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeBlast
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class LobbyWindow : MonoBehaviour
    {
        [SerializeField] private GameSession session;
        [SerializeField] private Image levelIcon;
        [SerializeField] private Image[] ballImages;
        [SerializeField] private TMP_Text levelName;
        [SerializeField] private TMP_Text levelNumber;
        [SerializeField] private TMP_Text coins;
        [SerializeField] private TMP_Text gems;
        [SerializeField] private RewardFlyEffect rewardFlyEffect;
        [SerializeField] private Button playButton;
        [SerializeField] private UpgradeButtonView[] upgradeButtons;
        [SerializeField] private GameObject upgradeButtonsRoot;

        public void Bind(GameSession owner)
        {
            if (session != null) session.Changed -= Refresh;
            session = owner;
            if (isActiveAndEnabled && owner != null) owner.Changed += Refresh;
            if (upgradeButtons != null) foreach (var view in upgradeButtons) if (view != null) view.Bind(owner);
            Refresh();
        }

        private void OnEnable()
        {
            if (session != null) session.Changed += Refresh;
            if (playButton != null) playButton.onClick.AddListener(Play);
            if (upgradeButtons != null) foreach (var view in upgradeButtons) if (view != null) view.Bind(session);
            Refresh();
        }

        private void Update()
        {
            if (!Application.IsPlaying(gameObject)) Refresh();
        }

        public void Refresh()
        {
            if (Application.IsPlaying(gameObject)) SetUpgradeVisibility(session != null && session.AreUpgradesUnlocked);
            if (session == null) return;
            var entry = session.Levels != null ? session.Levels.GetDisplayedLevel(session.LevelNumber) : null;
            var gameplay = session.Levels != null ? session.Levels.GetGameplayLevel(session.LevelNumber) : null;
            SetImage(levelIcon, gameplay != null && gameplay.LevelIcon != null ? gameplay.LevelIcon : entry != null ? entry.LevelIcon : null);
            var ballIcon = gameplay != null ? gameplay.BallIcon : entry != null ? entry.BallIcon : null;
            if (ballImages != null) foreach (var image in ballImages) SetImage(image, ballIcon);
            if (levelName != null) levelName.SetText(gameplay != null && !string.IsNullOrWhiteSpace(gameplay.Name) ? gameplay.Name : entry != null ? entry.Name : "Level " + session.LevelNumber);
            if (levelNumber != null) levelNumber.SetText(session.LevelNumber.ToString());
            if (rewardFlyEffect == null || !rewardFlyEffect.IsPlaying)
            {
                if (coins != null) coins.SetText(session.Coins.ToString());
                if (gems != null) gems.SetText(session.Gems.ToString());
            }
        }

        private void SetUpgradeVisibility(bool visible)
        {
            if (upgradeButtonsRoot != null)
            {
                if (upgradeButtonsRoot.activeSelf != visible) upgradeButtonsRoot.SetActive(visible);
                return;
            }
            if (upgradeButtons != null) foreach (var view in upgradeButtons)
                if (view != null && view.gameObject.activeSelf != visible) view.gameObject.SetActive(visible);
        }

        public void PlayRewards(int previousCoins, int previousGems)
        {
            if (session == null) return;
            Canvas.ForceUpdateCanvases();
            if (rewardFlyEffect != null) rewardFlyEffect.Play(previousCoins, session.Coins, previousGems, session.Gems, Refresh);
            else Refresh();
        }

        private static void SetImage(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private void Play()
        {
            if (!Application.IsPlaying(gameObject) || session == null) return;
            if (rewardFlyEffect != null) rewardFlyEffect.Cancel();
            session.Play();
        }

        private void OnDisable()
        {
            if (session != null) session.Changed -= Refresh;
            if (playButton != null) playButton.onClick.RemoveListener(Play);
        }
    }
}
