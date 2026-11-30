using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MergeBlast
{
    public sealed class DebugToggleView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Toggle toggle;
        private UnityAction<bool> callback;

        public void Configure(string text, bool value, UnityAction<bool> onChanged, TMP_FontAsset font)
        {
            label.text = text;
            if (font != null) label.font = font;
            if (callback != null) toggle.onValueChanged.RemoveListener(callback);
            callback = onChanged;
            toggle.SetIsOnWithoutNotify(value);
            if (callback != null) toggle.onValueChanged.AddListener(callback);
        }

        public void SetIsOnWithoutNotify(bool value) => toggle.SetIsOnWithoutNotify(value);
        private void OnDestroy() { if (callback != null && toggle != null) toggle.onValueChanged.RemoveListener(callback); }
    }
}
