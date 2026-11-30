using System;
using UnityEngine;
using DamageNumbersPro;

namespace MergeBlast
{
    [CreateAssetMenu(menuName = "Merge Blast/Feedback", fileName = "FeedbackSettings")]
    public sealed class FeedbackSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Cue
        {
            [Tooltip("Optional prefab. Leave empty to disable the effect. Third-party assets are not modified.")]
            public GameObject Prefab;
            public AudioClip Sound;
            [Min(0.1f)] public float Lifetime = 2f;
            [Min(0.01f)] public float Scale = 1f;
            [Min(0f)] public float CameraShake;
        }

        public Cue Shot = new Cue();
        public Cue Hit = new Cue();
        public Cue Spawn = new Cue();
        public Cue Merge = new Cue { CameraShake = 0.1125f };
        public DamageNumber MergeTextPrefab;
        public Cue BallDestroyed = new Cue { CameraShake = 0.045f };
        public Cue GeneratorDestroyed = new Cue { CameraShake = 0.1575f };
        public Cue Victory = new Cue();
        public Cue Defeat = new Cue();
        public Cue Evolution = new Cue();
        [Min(0f)] public float HitFlashDuration = 0.065f;
        public Color HitFlashColor = Color.white;
        [Range(0f, 1f)] public float HitFlashStrength = 0.8f;
        [Min(0f)] public float ShakeDecay = 10f;
        [Range(0f, 1f)] public float SoundVolume = 0.6f;
    }
}
