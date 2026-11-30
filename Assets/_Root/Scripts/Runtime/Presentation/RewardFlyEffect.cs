using System;
using AssetKits.ParticleImage;
using TMPro;
using UnityEngine;

namespace MergeBlast
{
    // Reuses two AssetKits emitters, as in Overcore. Only presentation follows the particles;
    // the wallet is credited once by GameSession, independent of animation or skipped windows.
    public sealed class RewardFlyEffect : MonoBehaviour
    {
        [Serializable]
        private sealed class CurrencyFlight
        {
            public ParticleImage Particles;
            public RectTransform Target;
            public TMP_Text Counter;
            [Min(0f)] public float StartDelay;
            private int from, to, total, finished;
            public bool Playing { get; private set; }

            public void Play(int previous, int current, int maxParticles)
            {
                Cancel();
                from = previous;
                to = current;
                finished = 0;
                total = Mathf.Clamp(current - previous, 0, Mathf.Max(1, maxParticles));
                Playing = total > 0 && Particles != null && Target != null;
                SetValue(Playing ? from : to);
                if (!Playing) return;
                Particles.gameObject.SetActive(true);
                Particles.Stop(true);
                Particles.attractorTarget = Target;
                Particles.startDelay = StartDelay;
                Particles.SetBurst(0, 0f, total);
                Particles.onParticleFinish.AddListener(OnParticleFinish);
                Particles.onLastParticleFinish.AddListener(OnLastParticleFinish);
                Particles.Play();
            }

            private void OnParticleFinish()
            {
                if (!Playing) return;
                finished = Mathf.Min(finished + 1, total);
                SetValue((int)(from + ((long)to - from) * finished / total));
            }

            private void OnLastParticleFinish()
            {
                SetValue(to);
                Playing = false;
                Unsubscribe();
            }

            public void Cancel()
            {
                Unsubscribe();
                if (Particles != null) Particles.Stop(true);
                Playing = false;
            }

            private void Unsubscribe()
            {
                if (Particles == null) return;
                Particles.onParticleFinish.RemoveListener(OnParticleFinish);
                Particles.onLastParticleFinish.RemoveListener(OnLastParticleFinish);
            }
            private void SetValue(int amount) { if (Counter != null) Counter.SetText(amount.ToString()); }
        }

        [SerializeField] private CurrencyFlight coins = new CurrencyFlight();
        [SerializeField] private CurrencyFlight gems = new CurrencyFlight();
        [SerializeField, Min(1)] private int maxParticlesPerCurrency = 24;
        public bool IsPlaying => coins.Playing || gems.Playing;
        private Action onComplete;

        public void Play(int previousCoins, int currentCoins, int previousGems, int currentGems, Action completed)
        {
            Cancel();
            onComplete = completed;
            coins.Play(previousCoins, currentCoins, maxParticlesPerCurrency);
            gems.Play(previousGems, currentGems, maxParticlesPerCurrency);
            if (!IsPlaying) Complete();
        }

        private void Update() { if (onComplete != null && !IsPlaying) Complete(); }
        private void Complete() { var callback = onComplete; onComplete = null; callback?.Invoke(); }
        public void Cancel() { onComplete = null; coins.Cancel(); gems.Cancel(); }
        private void OnDisable() => Cancel();
    }
}
