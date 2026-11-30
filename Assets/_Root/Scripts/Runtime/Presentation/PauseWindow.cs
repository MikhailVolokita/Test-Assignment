using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeBlast
{
    [DisallowMultipleComponent]
    public sealed class PauseWindow : MonoBehaviour
    {
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text generatorsText;
        [SerializeField] private Button resumeButton;
        private BattleController battle;

        public void Bind(BattleController owner) => battle = owner;

        public void Refresh()
        {
            if (battle == null || battle.Simulation == null) return;
            if (coinsText != null) coinsText.SetText("{0}", battle.Simulation.Coins);
            if (generatorsText != null) generatorsText.SetText("{0}", battle.Simulation.DestroyedGenerators);
        }

        private void OnEnable() { if (resumeButton != null) resumeButton.onClick.AddListener(Resume); }
        private void OnDisable() { if (resumeButton != null) resumeButton.onClick.RemoveListener(Resume); }
        private void Resume() => battle?.ResumeBattle();
    }
}
