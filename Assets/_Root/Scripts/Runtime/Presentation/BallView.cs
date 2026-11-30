using TMPro;
using System.Globalization;
using DamageNumbersPro;
using UnityEngine;

namespace MergeBlast
{
    public sealed class BallView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private TMP_Text healthLabel;
        [SerializeField] private LineRenderer spawnProgress;
        [Tooltip("Default Damage Numbers Pro prefab. A ball tier or generator setting can override it.")]
        [SerializeField] private DamageNumber damageNumberPrefab;
        private DamageNumber activeDamageNumberPrefab;
        private Color baseColor;
        private static readonly int HitFlashColorId = Shader.PropertyToID("_HitFlashColor");
        private static readonly int HitFlashAmountId = Shader.PropertyToID("_HitFlashAmount");
        private MaterialPropertyBlock flashProperties;
        private Color flashColor = Color.white;
        private float flashDuration;
        private float flashStrength;
        private float appliedFlashAmount = -1f;
        private float flashUntil;
        private float lastHealth = -1f;
        private float ringRadius;
        private Sprite appliedSprite;
        private float appliedDiameter = -1f;

        public void Configure(BallState ball, BattleSettings settings, BallThemesSettings.Theme theme = null)
        {
            var overridePrefab = ball.IsGenerator ? settings.GeneratorDamageNumberPrefab : ball.Tier.DamageNumberPrefab;
            activeDamageNumberPrefab = overridePrefab != null ? overridePrefab : damageNumberPrefab;
            float diameter = ball.IsGenerator
                ? settings.GeneratorRadius * 2f * settings.GeneratorVisualScale
                : ball.Tier.VisualDiameter * ball.Tier.VisualScale;
            appliedSprite = null;
            appliedDiameter = -1f;
            body.transform.localRotation = Quaternion.identity;
            healthLabel.fontSize = Mathf.Min(4.8f, diameter * 3.5f);
            healthLabel.rectTransform.sizeDelta = new Vector2(diameter * 1.4f, diameter);
            spawnProgress.gameObject.SetActive(ball.IsGenerator);
            ringRadius = ball.Radius * 1.09f;
            flashUntil = 0f;
            ApplyFlash(0f);
            lastHealth = -1;
            Render(ball, settings, 1f, theme);
        }

        public void Flash(float duration, Color color, float strength)
        {
            flashDuration = Mathf.Max(0f, duration);
            flashUntil = Time.time + flashDuration;
            flashColor = color;
            flashStrength = Mathf.Clamp01(strength);
            appliedFlashAmount = -1f;
            ApplyFlash(flashDuration > 0f ? flashStrength : 0f);
        }

        private void ApplyFlash(float amount)
        {
            if (body == null || amount == appliedFlashAmount) return;
            if (flashProperties == null) flashProperties = new MaterialPropertyBlock();
            body.GetPropertyBlock(flashProperties);
            flashProperties.SetColor(HitFlashColorId, flashColor);
            flashProperties.SetFloat(HitFlashAmountId, amount);
            body.SetPropertyBlock(flashProperties);
            appliedFlashAmount = amount;
        }

        private void OnDisable()
        {
            flashUntil = 0f;
            ApplyFlash(0f);
        }

        public void ShowDamage(float damage, Vector2 position)
        {
            if (damage <= 0f || activeDamageNumberPrefab == null) return;
            activeDamageNumberPrefab.Spawn(new Vector3(position.x, position.y, -0.15f), -damage);
        }

        public void Render(BallState ball, BattleSettings settings, float alpha, BallThemesSettings.Theme theme = null)
        {
            ApplyAppearance(ball, settings, theme);
            transform.position = Vector2.Lerp(ball.PreviousPosition, ball.Position, alpha);
            body.color = baseColor;
            float remaining = flashDuration > 0f ? Mathf.Clamp01((flashUntil - Time.time) / flashDuration) : 0f;
            ApplyFlash(flashStrength * remaining);
            if (lastHealth != ball.Health)
            {
                lastHealth = ball.Health;
                healthLabel.SetText(ball.Health.ToString("0.###", CultureInfo.InvariantCulture));
            }
            if (!ball.IsGenerator) return;
            body.transform.localRotation = Quaternion.Euler(0f, 0f, ball.Age * 28f);
            float fill = Mathf.Clamp01(ball.SpawnClock / settings.SpawnInterval);
            int segments = Mathf.CeilToInt(fill * 48f);
            spawnProgress.positionCount = segments > 0 ? segments + 1 : 0;
            for (int i = 0; i <= segments && segments > 0; i++)
            {
                float angle = Mathf.PI * 0.5f - i / (float)segments * fill * Mathf.PI * 2f;
                spawnProgress.SetPosition(i, new Vector3(Mathf.Cos(angle) * ringRadius, Mathf.Sin(angle) * ringRadius, -0.02f));
            }
        }

        private void ApplyAppearance(BallState ball, BattleSettings settings, BallThemesSettings.Theme theme)
        {
            Sprite sprite;
            if (ball.IsGenerator)
            {
                sprite = settings.GeneratorSprite;
                baseColor = settings.GeneratorTint;
                if (theme != null)
                    theme.ResolveSpiked(ball.Tier != null ? ball.Tier.Nominal : settings.GeneratorAppearanceNominal, sprite, baseColor, out sprite, out baseColor);
            }
            else if (theme != null) theme.Resolve(ball.Tier, out sprite, out baseColor);
            else
            {
                sprite = ball.Tier.Sprite;
                baseColor = ball.Tier.Tint;
            }
            float diameter = ball.IsGenerator
                ? settings.GeneratorRadius * 2f * settings.GeneratorVisualScale
                : ball.Tier.VisualDiameter * ball.Tier.VisualScale;
            if (sprite == appliedSprite && Mathf.Approximately(diameter, appliedDiameter)) return;
            body.sprite = sprite;
            var size = sprite != null ? sprite.bounds.size : Vector3.one;
            float longest = Mathf.Max(0.001f, Mathf.Max(size.x, size.y));
            body.transform.localScale = Vector3.one * (diameter / longest);
            appliedSprite = sprite;
            appliedDiameter = diameter;
        }
    }
}
