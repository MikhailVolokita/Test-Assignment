using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeBlast
{
    [DisallowMultipleComponent]
    public sealed class ResultWindow : MonoBehaviour
    {
        [SerializeField] private RectTransform coinsItem;
        [SerializeField] private RectTransform gemsItem;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text gemsText;
        [SerializeField] private Button continueButton;
        [Header("Reward appearance")]
        [SerializeField, Min(0f)] private float appearanceDelay = 0.15f;
        [SerializeField, Min(0.01f)] private float appearanceDuration = 0.3f;
        [SerializeField, Min(0f)] private float itemStagger = 0.12f;
        [SerializeField] private Ease appearanceEase = Ease.OutBack;
        [Header("Reward counter")]
        [SerializeField, Min(0.01f)] private float countDuration = 1.5f;
        [SerializeField] private Ease countEase = Ease.OutCubic;
        private Sequence revealSequence;
        private Action onContinue;
        private Vector3 coinsScale;
        private Vector3 gemsScale;
        private bool poseCached;

        public void Show(int coins, int gems, Action continuation)
        {
            revealSequence?.Kill();
            revealSequence = null;
            CachePose();
            onContinue = continuation;
            HideItems();
            SetCount(coinsText, coins > 0 ? 1 : 0);
            SetCount(gemsText, gems > 0 ? 1 : 0);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (continueButton != null) continueButton.interactable = true;
            if (coins <= 0 && gems <= 0) return;
            revealSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            AddItem(coinsItem, coinsText, coinsScale, Mathf.Max(0, coins), appearanceDelay);
            AddItem(gemsItem, gemsText, gemsScale, Mathf.Max(0, gems), appearanceDelay + (coins > 0 ? itemStagger : 0f));
        }

        private void AddItem(RectTransform item, TMP_Text label, Vector3 scale, int amount, float delay)
        {
            if (item == null || amount <= 0) return;
            item.gameObject.SetActive(true);
            revealSequence.Insert(delay, item.DOScale(scale, Mathf.Max(0.01f, appearanceDuration)).From(Vector3.zero).SetEase(appearanceEase));
            int displayed = amount > 0 ? 1 : 0;
            revealSequence.Insert(delay + appearanceDuration, DOTween.To(() => displayed,
                number => { displayed = Mathf.Clamp(number, amount > 0 ? 1 : 0, amount); SetCount(label, displayed); },
                amount, Mathf.Max(0.01f, countDuration)).SetEase(countEase).OnComplete(() => SetCount(label, amount)));
        }

        private static void SetCount(TMP_Text label, int count) { if (label != null) label.SetText(count.ToString()); }
        private void OnEnable() { if (continueButton != null) continueButton.onClick.AddListener(Continue); }
        private void Continue()
        {
            var callback = onContinue;
            if (callback == null) return;
            onContinue = null;
            if (continueButton != null) continueButton.interactable = false;
            callback();
        }

        public void Hide() { onContinue = null; gameObject.SetActive(false); }
        private void CachePose()
        {
            if (poseCached) return;
            if (coinsItem != null) coinsScale = coinsItem.localScale;
            if (gemsItem != null) gemsScale = gemsItem.localScale;
            poseCached = true;
        }

        private void HideItems()
        {
            if (coinsItem != null) { if (poseCached) coinsItem.localScale = coinsScale; coinsItem.gameObject.SetActive(false); }
            if (gemsItem != null) { if (poseCached) gemsItem.localScale = gemsScale; gemsItem.gameObject.SetActive(false); }
        }

        private void OnDisable()
        {
            if (continueButton != null) continueButton.onClick.RemoveListener(Continue);
            revealSequence?.Kill();
            revealSequence = null;
            onContinue = null;
            HideItems();
        }
    }
}
