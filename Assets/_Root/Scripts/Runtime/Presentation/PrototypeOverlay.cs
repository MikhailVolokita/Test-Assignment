using UnityEngine;

namespace MergeBlast
{
    // Keeps the existing scene reference; all visible UI belongs to editable window prefabs.
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class PrototypeOverlay : MonoBehaviour
    {
        [SerializeField] private BattleController battle;
        [SerializeField] private WindowFactory windows;
        private GameSession session;
        private GameHUD hud;
        private PauseWindow pause;

        private void Start()
        {
            if (battle == null) { enabled = false; return; }
            session = battle.GetComponent<GameSession>();
            if (windows == null) windows = FindFirstObjectByType<WindowFactory>();
            if (windows == null)
            {
                Debug.LogError("Gameplay UI: assign a WindowFactory under the scene Canvas.", this);
                enabled = false;
                return;
            }
            hud = windows.GetOrCreate<GameHUD>("GameHUD");
            pause = windows.GetOrCreate<PauseWindow>("Pause");
            hud.Bind(battle);
            pause.Bind(battle);
            Refresh();
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            if (hud == null || pause == null || battle == null || battle.Simulation == null) return;
            var status = battle.Simulation.Status;
            bool inBattle = !battle.IsDebugMenuOpen && (session == null || (!session.IsLobbyVisible && !session.IsResultVisible));
            bool showHud = inBattle && (status == BattleStatus.Playing || status == BattleStatus.Paused);
            SetVisible(hud.gameObject, showHud);
            if (showHud) hud.Refresh(session == null || !session.IsBattleRewardsVisible);
            bool showPause = inBattle && status == BattleStatus.Paused;
            if (showPause && !pause.gameObject.activeSelf) pause.transform.SetAsLastSibling();
            SetVisible(pause.gameObject, showPause);
            if (showPause) pause.Refresh();
        }

        private static void SetVisible(GameObject target, bool visible)
        {
            if (target.activeSelf != visible) target.SetActive(visible);
        }

        private void OnDisable()
        {
            if (hud != null) hud.gameObject.SetActive(false);
            if (pause != null) pause.gameObject.SetActive(false);
        }
    }
}
