using UnityEngine;
using UnityEngine.UI;

namespace MergeBlast
{
    // Keeps overcore's original rotated side button and its icon.
    [RequireComponent(typeof(Button))]
    public sealed class GameplayDebugButton : MonoBehaviour
    {
        private GameplayDebugOverlay overlay;
        private Button button;

        public void Configure(GameplayDebugOverlay owner)
        {
            overlay = owner;
            button = GetComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.RemoveListener(Toggle);
            button.onClick.AddListener(Toggle);
        }

        private void Toggle() => overlay.TogglePanel();
        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Toggle);
        }
    }
}
