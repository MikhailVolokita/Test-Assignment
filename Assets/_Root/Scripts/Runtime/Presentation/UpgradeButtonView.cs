using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeBlast
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class UpgradeButtonView : MonoBehaviour
    {
        [SerializeField] private UpgradesSettings settings;
        [SerializeField] private UpgradeType type;
        [SerializeField] private GameSession session;
        [Header("Labels and controls")]
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text level;
        [SerializeField] private TMP_Text value;
        [SerializeField] private TMP_Text price;
        [SerializeField] private Slider progress;
        [SerializeField] private Image whiteProgress;
        [Header("Icon")]
        [SerializeField] private Image icon;
        [SerializeField] private Image cannonBarrel;
        [SerializeField] private Image cannonBase;
        [SerializeField] private Image leftWheel;
        [SerializeField] private Image rightWheel;
        [Header("Available colors")]
        [SerializeField] private Image background;
        [SerializeField] private Image topBackground;
        [SerializeField] private Color priceColor = Color.white;
        [SerializeField] private Color backgroundColor = Color.white;
        [SerializeField] private Color topBackgroundColor = Color.white;
        [Header("Insufficient funds colors")]
        [SerializeField] private Color insufficientPriceColor = new Color(0.98f, 0.3f, 0.41f);
        [SerializeField] private Color insufficientBackgroundColor = new Color(0.5f, 0.5f, 0.5f);
        [SerializeField] private Color insufficientTopBackgroundColor = new Color(0.35f, 0.35f, 0.35f);
        [Header("Feedback")]
        [SerializeField] private ParticleSystem upgradeParticle;
        [SerializeField] private Color evolutionFlashColor = new Color(1f, 0.85f, 0.25f);
        private GameSession subscribedSession;
        private Tween buttonTween;
        private Tween progressTween;
        private Vector3 restScale;
        private Vector2 restPosition;
        private bool cachedPose;
        private bool evolving;

        public UpgradeType Type => type;
        private int CurrentLevel => session != null ? session.GetUpgradeLevel(type) : 1;
        private UpgradeTrackSettings Track => settings != null ? settings.GetTrack(type) : null;

        private void OnEnable() { cachedPose = false; Bind(session); }
        private void Update() { if (!Application.IsPlaying(gameObject)) Refresh(); }

        public void Bind(GameSession owner)
        {
            Unsubscribe();
            session = owner;
            if (owner != null) settings = owner.Upgrades;
            if (Application.IsPlaying(gameObject) && owner != null)
            {
                subscribedSession = owner;
                owner.Changed += Refresh;
                owner.UpgradePurchased += OnPurchased;
            }
            if (button != null) { button.onClick.RemoveListener(Buy); button.onClick.AddListener(Buy); }
            Refresh();
        }

        public void Refresh()
        {
            var entry = Track != null ? Track.GetLevel(CurrentLevel) : null;
            if (entry == null) return;
            bool max = CurrentLevel >= Track.LevelCount;
            int coins = session != null ? session.Coins : settings.StartingCoins;
            bool affordable = !max && coins >= entry.Price;
            if (title != null) title.SetText(Track.Title);
            if (level != null) level.SetText("LV. " + CurrentLevel);
            if (value != null) value.SetText(entry.Value.ToString("0.##", CultureInfo.InvariantCulture) + (type == UpgradeType.Income ? "x" : ""));
            if (price != null) { price.SetText(max ? "MAX" : entry.Price.ToString()); price.color = affordable ? priceColor : insufficientPriceColor; }
            if (background != null) background.color = affordable ? backgroundColor : insufficientBackgroundColor;
            if (topBackground != null) topBackground.color = affordable ? topBackgroundColor : insufficientTopBackgroundColor;
            if (button != null) button.interactable = !max && !evolving;
            if (!evolving) ApplyIcon(entry);
            if (progress != null && !evolving && (progressTween == null || !progressTween.IsActive())) SetProgress();
        }

        private void ApplyIcon(UpgradeTrackSettings.Level entry)
        {
            bool cannon = type == UpgradeType.Cannon && entry.CannonIcon != null;
            if (cannon)
            {
                SetImage(cannonBase, entry.CannonIcon.Base);
                SetImage(cannonBarrel, entry.CannonIcon.Barrel);
                SetImage(leftWheel, entry.CannonIcon.Wheel);
                SetImage(rightWheel, entry.CannonIcon.Wheel);
            }
            else
            {
                SetImage(icon, entry.Icon);
                if (cannonBarrel != null) cannonBarrel.gameObject.SetActive(false);
                if (leftWheel != null) leftWheel.gameObject.SetActive(false);
                if (rightWheel != null) rightWheel.gameObject.SetActive(false);
            }
        }

        private static void SetImage(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.gameObject.SetActive(sprite != null);
            image.sprite = sprite;
        }

        private void SetProgress()
        {
            if (progress == null || settings == null) return;
            progress.minValue = 0f;
            progress.maxValue = 1f;
            progress.SetValueWithoutNotify(settings.GetProgressSegments(CurrentLevel) / (float)Mathf.Max(1, settings.EvolutionStep));
        }

        private void Buy()
        {
            if (!Application.IsPlaying(gameObject) || session == null) return;
            if (session.TryPurchase(type)) return;
            CachePose();
            buttonTween?.Kill(true);
            ((RectTransform)transform).anchoredPosition = restPosition;
            buttonTween = ((RectTransform)transform).DOShakeAnchorPos(0.25f, new Vector2(14f, 0f), 16, 90f, false, true).SetUpdate(true).SetLink(gameObject);
        }

        private void OnPurchased(UpgradeType purchased, int previous, int current)
        {
            if (purchased != type) return;
            CachePose();
            buttonTween?.Kill(true);
            transform.localScale = restScale;
            buttonTween = transform.DOPunchScale(restScale * -0.1f, 0.25f, 1).SetUpdate(true).SetLink(gameObject);
            if (upgradeParticle != null)
            {
                upgradeParticle.gameObject.SetActive(true);
                upgradeParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                upgradeParticle.Clear(true);
                upgradeParticle.Play(true);
            }
            if (current % Mathf.Max(1, settings.EvolutionStep) == 0) PlayEvolution();
            else if (progress != null)
            {
                progressTween?.Kill();
                progressTween = progress.DOValue(settings.GetProgressSegments(current) / (float)Mathf.Max(1, settings.EvolutionStep), 0.2f).SetUpdate(true).SetLink(gameObject);
            }
        }

        private void PlayEvolution()
        {
            if (progress == null) { Refresh(); return; }
            progressTween?.Kill();
            evolving = true;
            var sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            sequence.Append(progress.DOValue(1f, 0.1f));
            if (whiteProgress != null)
            {
                whiteProgress.color = new Color(evolutionFlashColor.r, evolutionFlashColor.g, evolutionFlashColor.b, 0f);
                sequence.Append(whiteProgress.DOFade(0.85f, settings.EvolutionDuration * 0.5f));
                sequence.Append(whiteProgress.DOFade(0f, settings.EvolutionDuration * 0.5f));
            }
            else sequence.AppendInterval(settings.EvolutionDuration);
            progressTween = sequence.OnComplete(() => { evolving = false; progressTween = null; SetProgress(); Refresh(); });
            Refresh();
        }

        private void CachePose()
        {
            if (cachedPose) return;
            restScale = transform.localScale;
            restPosition = ((RectTransform)transform).anchoredPosition;
            cachedPose = true;
        }

        private void Unsubscribe()
        {
            if (subscribedSession == null) return;
            subscribedSession.Changed -= Refresh;
            subscribedSession.UpgradePurchased -= OnPurchased;
            subscribedSession = null;
        }

        private void OnDisable()
        {
            Unsubscribe();
            if (button != null) button.onClick.RemoveListener(Buy);
            buttonTween?.Kill(); progressTween?.Kill(); buttonTween = progressTween = null;
            evolving = false;
            if (cachedPose) { transform.localScale = restScale; ((RectTransform)transform).anchoredPosition = restPosition; }
            if (whiteProgress != null) { var color = whiteProgress.color; color.a = 0f; whiteProgress.color = color; }
        }
    }
}
