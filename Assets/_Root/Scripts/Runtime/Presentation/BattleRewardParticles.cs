using System;
using System.Collections.Generic;
using AssetKits.ParticleImage;
using AssetKits.ParticleImage.Enumerations;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace MergeBlast
{
    // The HUD displays collected battle rewards. It never grants wallet currency.
    public sealed class BattleRewardParticles : MonoBehaviour
    {
        // AssetKits multiplies particle velocity by 100; settings use UI units per second.
        private const float ParticleSpeedUnit = 100f;
        [SerializeField] private BattleRewardParticlesSettings settings;
        [SerializeField] private RectTransform particlesRoot;
        [SerializeField] private RectTransform coinsTarget;
        [SerializeField] private RectTransform gemsTarget;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text gemsText;
        private sealed class Flight
        {
            public ParticleImage Particles;
            public bool Active, Completed, IsCoins;
            public int Amount, Count, Arrived, Credited;
        }
        private readonly Stack<Flight> available = new Stack<Flight>();
        private readonly List<Flight> active = new List<Flight>();
        private BattleController battle;
        private Canvas canvas;
        private Action finished;
        private int shownCoins, shownGems;
        public bool HasPendingFlights => active.Count > 0;

        public void BeginBattle(BattleController owner)
        {
            Clear();
            Unsubscribe();
            battle = owner;
            if (settings == null || settings.ParticlePrefab == null || particlesRoot == null || battle == null || battle.Simulation == null) return;
            gameObject.SetActive(true);
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            shownCoins = shownGems = 0;
            RefreshCounters();
            battle.Simulation.BallRemoved += OnBallRemoved;
            battle.Simulation.StatusChanged += OnStatusChanged;
            while (available.Count < Mathf.Max(0, settings.PrewarmBursts)) available.Push(CreateFlight());
        }

        private Flight CreateFlight()
        {
            var flight = new Flight { Particles = Instantiate(settings.ParticlePrefab, particlesRoot, false) };
            flight.Particles.name = "Pooled reward burst";
            flight.Particles.Stop(true);
            flight.Particles.onParticleFinish.AddListener(() => OnArrival(flight));
            flight.Particles.onLastParticleFinish.AddListener(() => { if (flight.Active) { CreditRemainder(flight); flight.Completed = true; } });
            flight.Particles.gameObject.SetActive(false);
            return flight;
        }

        private void OnBallRemoved(BallState ball, BallRemoval reason)
        {
            if (reason != BallRemoval.Destroyed) return;
            int coins = ball.IsGenerator ? battle.Settings.GeneratorKillReward : ball.Tier.KillReward;
            var rewards = battle.Settings.Rewards;
            int gems = rewards != null ? (ball.IsGenerator ? rewards.GeneratorGems : rewards.EnemyGems) : 0;
            var screen = battle.BattleCamera.WorldToScreenPoint(new Vector3(ball.Position.x, ball.Position.y, 0f));
            if (screen.z <= 0f) return;
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(particlesRoot, screen, uiCamera, out var position)) return;
            PlayFlight(coins, true, position);
            PlayFlight(gems, false, position);
        }

        private void PlayFlight(int amount, bool isCoins, Vector2 position)
        {
            var target = isCoins ? coinsTarget : gemsTarget;
            var texture = isCoins ? settings.CoinsTexture : settings.GemsTexture;
            if (amount <= 0 || target == null || texture == null) return;
            var flight = available.Count > 0 ? available.Pop() : CreateFlight();
            flight.Amount = amount;
            flight.IsCoins = isCoins;
            flight.Count = Mathf.Clamp(amount, 1, Mathf.Max(1, settings.MaxParticlesPerReward));
            flight.Arrived = flight.Credited = 0;
            flight.Completed = false;
            var particles = flight.Particles;
            particles.gameObject.SetActive(true);
            particles.Stop(true);
            var rect = particles.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.localPosition = new Vector3(position.x, position.y, 0f);
            rect.localScale = Vector3.one;
            particles.raycastTarget = false;
            particles.maskable = false;
            particles.texture = texture;
            particles.timeScale = AssetKits.ParticleImage.Enumerations.TimeScale.Unscaled;
            particles.PlayMode = AssetKits.ParticleImage.Enumerations.PlayMode.None;
            particles.loop = false;
            particles.duration = 0.05f;
            particles.startDelay = 0f;
            float delay = Mathf.Max(0f, settings.DelayBeforeFlight);
            float duration = Mathf.Max(0.01f, settings.FlightDuration);
            float lifetime = delay + duration;
            particles.lifetime = new ParticleSystem.MinMaxCurve(lifetime);
            float scaleMultiplier = isCoins ? settings.CoinsScaleMultiplier : settings.GemsScaleMultiplier;
            particles.startSize = new SeparatedMinMaxCurve(Mathf.Max(1f, settings.ParticleSize) * Mathf.Max(0.01f, scaleMultiplier));
            particles.startColor = new ParticleSystem.MinMaxGradient(Color.white);
            particles.colorOverLifetime = new ParticleSystem.MinMaxGradient(Color.white);
            particles.sizeOverLifetime = new SeparatedMinMaxCurve(1f);
            particles.shape = EmitterShape.Circle;
            particles.circleRadius = Mathf.Max(0f, settings.ScatterRadius);
            particles.startSpeed = new ParticleSystem.MinMaxCurve(Mathf.Max(0f, settings.ScatterSpeed) / ParticleSpeedUnit);
            particles.speedOverLifetime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            particles.gravityEnabled = particles.noiseEnabled = particles.vortexEnabled = particles.velocityEnabled = false;
            particles.trailsEnabled = false;
            particles.alignToDirection = false;
            particles.attractorEnabled = true;
            particles.attractorTarget = target;
            particles.attractorType = AttractorType.Pivot;
            var curve = new AnimationCurve(new Keyframe(0f, 0f));
            if (delay > 0f) curve.AddKey(new Keyframe(delay / lifetime, 0f));
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f;
                curve.AddKey(new Keyframe((delay + duration * t) / lifetime, Mathf.Clamp01(DOVirtual.EasedValue(0f, 1f, t, settings.FlightEase))));
            }
            particles.attractorLerp = new ParticleSystem.MinMaxCurve(1f, curve);
            particles.rateOverTime = particles.rateOverLifetime = particles.rateOverDistance = 0f;
            particles.SetBurst(0, 0f, flight.Count);
            flight.Active = true;
            active.Add(flight);
            particles.Play();
        }

        private void OnArrival(Flight flight)
        {
            if (!flight.Active || flight.Completed) return;
            flight.Arrived = Mathf.Min(flight.Count, flight.Arrived + 1);
            Credit(flight, (int)((long)flight.Amount * flight.Arrived / flight.Count));
        }
        private void CreditRemainder(Flight flight) => Credit(flight, flight.Amount);
        private void Credit(Flight flight, int total)
        {
            int delta = total - flight.Credited;
            flight.Credited = total;
            if (flight.IsCoins) shownCoins = (int)Math.Min(int.MaxValue, (long)shownCoins + delta);
            else shownGems = (int)Math.Min(int.MaxValue, (long)shownGems + delta);
            RefreshCounters();
        }
        private void RefreshCounters()
        {
            if (coinsText != null) coinsText.SetText(shownCoins.ToString());
            if (gemsText != null) gemsText.SetText(shownGems.ToString());
        }

        private void Update()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var flight = active[i];
                if (!flight.Completed) continue;
                Release(flight);
                active.RemoveAt(i);
            }
            if (finished != null && active.Count == 0) Finish();
        }
        public void CompleteBattle(Action callback)
        {
            finished = callback;
            if (!isActiveAndEnabled || active.Count == 0) Finish();
        }
        private void Finish()
        {
            var callback = finished;
            finished = null;
            gameObject.SetActive(false);
            callback?.Invoke();
        }
        private void Release(Flight flight)
        {
            flight.Active = false;
            flight.Particles.Stop(true);
            flight.Particles.gameObject.SetActive(false);
            available.Push(flight);
        }
        private void Clear()
        {
            finished = null;
            foreach (var flight in active) Release(flight);
            active.Clear();
        }
        private void OnStatusChanged(BattleStatus status)
        {
            if (status != BattleStatus.Ready) return;
            Clear();
            shownCoins = shownGems = 0;
            RefreshCounters();
        }
        private void Unsubscribe()
        {
            if (battle == null || battle.Simulation == null) return;
            battle.Simulation.BallRemoved -= OnBallRemoved;
            battle.Simulation.StatusChanged -= OnStatusChanged;
        }
        private void OnDisable() { Clear(); Unsubscribe(); }
    }
}
