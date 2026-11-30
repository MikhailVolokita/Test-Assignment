using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeBlast
{
    // Uses the NamedButton prefab from overcore, with explicit callbacks instead of DI.
    public sealed class DebugActionButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text namePlaceholder;
        [SerializeField] private Button button;
        private Action callback;

        public void Configure(string label, Action action)
        {
            namePlaceholder.SetText(label);
            namePlaceholder.raycastTarget = false;
            namePlaceholder.fontSizeMin = 18f;
            namePlaceholder.fontSizeMax = 42f;
            namePlaceholder.enableAutoSizing = true;
            callback = action;
            button.interactable = action != null;
            button.onClick.RemoveListener(OnClick);
            button.onClick.AddListener(OnClick);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        public void SetLabel(string label) => namePlaceholder.SetText(label);
        public void SetInteractable(bool value) => button.interactable = value;
        private void OnClick() => callback?.Invoke();
        private void OnDestroy() => button.onClick.RemoveListener(OnClick);
    }
}
