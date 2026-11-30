using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeBlast
{
    [DisallowMultipleComponent]
    public sealed class GameHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text elapsedText;
        [SerializeField] private TMP_Text mergesText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private GameObject coinsGroup;
        [SerializeField] private GameObject movementHint;
        [SerializeField] private Button pauseButton;
        [SerializeField] private string elapsedFormat = "{0:0}s";
        private BattleController battle;

        public void Bind(BattleController owner) => battle = owner;

        public void Refresh(bool showCoins)
        {
            if (battle == null || battle.Simulation == null) return;
            var sim = battle.Simulation;
            if (elapsedText != null) elapsedText.SetText(elapsedFormat, Mathf.Floor(sim.Elapsed));
            if (mergesText != null) mergesText.SetText("{0}", sim.MergeCount);
            if (coinsText != null) coinsText.SetText("{0}", sim.Coins);
            if (coinsGroup != null && coinsGroup.activeSelf != showCoins) coinsGroup.SetActive(showCoins);
            bool showHint = sim.Status == BattleStatus.Playing;
            if (movementHint != null && movementHint.activeSelf != showHint) movementHint.SetActive(showHint);
        }

        private void OnEnable() { if (pauseButton != null) pauseButton.onClick.AddListener(Pause); }
        private void OnDisable() { if (pauseButton != null) pauseButton.onClick.RemoveListener(Pause); }
        private void Pause() => battle?.PauseBattle();
    }
}
