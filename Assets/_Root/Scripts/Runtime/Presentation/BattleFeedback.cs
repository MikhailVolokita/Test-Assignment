using System.Collections.Generic;
using UnityEngine;

namespace MergeBlast
{
    public sealed class BattleFeedback : MonoBehaviour
    {
        private sealed class ActiveEffect
        {
            public GameObject Instance;
            public GameObject Prefab;
            public float TimeLeft;
        }

        [SerializeField] private AudioSource audioSource;
        private readonly List<ActiveEffect> active = new List<ActiveEffect>();
        private readonly Stack<ActiveEffect> freeLeases = new Stack<ActiveEffect>();
        private readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
        private FeedbackSettings settings;
        private float shake;
        public Vector2 CameraOffset { get; private set; }

        public void Configure(FeedbackSettings value) => settings = value;

        public void Play(FeedbackSettings.Cue cue, Vector2 position)
        {
            if (cue == null) return;
            shake = Mathf.Max(shake, cue.CameraShake);
            if (cue.Sound != null && audioSource != null) audioSource.PlayOneShot(cue.Sound, settings != null ? settings.SoundVolume : 1f);
            if (cue.Prefab == null) return;
            if (!pools.TryGetValue(cue.Prefab, out var pool))
            {
                pool = new Stack<GameObject>();
                pools.Add(cue.Prefab, pool);
            }
            GameObject instance = null;
            while (pool.Count > 0 && instance == null) instance = pool.Pop();
            if (instance == null) instance = Instantiate(cue.Prefab, transform);
            instance.transform.SetPositionAndRotation(new Vector3(position.x, position.y, -0.1f), Quaternion.identity);
            instance.transform.localScale = cue.Prefab.transform.localScale * cue.Scale;
            instance.SetActive(true);
            // Explicitly restart particle prefabs even if Play On Awake is disabled.
            foreach (var particles in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                particles.Clear(true);
                particles.Play(true);
            }
            var lease = freeLeases.Count > 0 ? freeLeases.Pop() : new ActiveEffect();
            lease.Instance = instance;
            lease.Prefab = cue.Prefab;
            lease.TimeLeft = cue.Lifetime;
            active.Add(lease);
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var effect = active[i];
                effect.TimeLeft -= dt;
                if (effect.TimeLeft > 0f) continue;
                Release(effect);
                active.RemoveAt(i);
            }
            shake *= Mathf.Exp(-(settings != null ? settings.ShakeDecay : 10f) * dt);
            CameraOffset = shake > 0.001f ? UnityEngine.Random.insideUnitCircle * shake : Vector2.zero;
        }

        public void Clear()
        {
            foreach (var effect in active) Release(effect);
            active.Clear();
            if (audioSource != null) audioSource.Stop();
            shake = 0f;
            CameraOffset = Vector2.zero;
        }

        private void Release(ActiveEffect effect)
        {
            // A third-party prefab may destroy itself; do not keep a missing object in the pool.
            if (effect.Instance != null)
            {
                effect.Instance.SetActive(false);
                pools[effect.Prefab].Push(effect.Instance);
            }
            effect.Instance = null;
            effect.Prefab = null;
            freeLeases.Push(effect);
        }
    }
}
