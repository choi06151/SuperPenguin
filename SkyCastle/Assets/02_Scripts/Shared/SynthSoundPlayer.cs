using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SkyCastle.Shared
{
    /// <summary>효과음을 코드로 합성해 재생한다.</summary>
    public sealed class SynthSoundPlayer : MonoBehaviour, ISoundPlayer
    {
        private const int SampleRate = 22050;
        private const float MinInterval = 0.05f;

        private AudioSource _source;
        private AudioClip[] _clips;
        private float[] _lastPlayed;

        public void Play(SoundId id)
        {
            var index = (int)id;
            if (Time.unscaledTime - _lastPlayed[index] < MinInterval)
            {
                return;
            }

            _lastPlayed[index] = Time.unscaledTime;
            _source.PlayOneShot(_clips[index]);
        }

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _clips = new[]
            {
                Make(0.12f, t => ((Random.value * 2 - 1) * 0.5f) + Sine(90, t)),
                Make(0.18f, t => Sine(420 - (1400 * t), t)),
                Make(0.12f, t => Sine(t < 0.05f ? 990 : 1320, t) * 0.5f),
                Make(0.2f, t => Sine(t < 0.08f ? 520 : 780, t) * 0.6f),
                Make(0.6f, t => Sine(t < 0.15f ? 523 : t < 0.3f ? 659 : 1046, t) * 0.7f),
                Make(0.6f, t => (Sine(300 - (300 * t), t) * 0.6f) + ((Random.value * 2 - 1) * 0.2f)),
            };
            _lastPlayed = new float[_clips.Length];
        }

        private static float Sine(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);

        private static AudioClip Make(float seconds, Func<float, float> wave)
        {
            var count = (int)(seconds * SampleRate);
            var data = new float[count];
            for (var i = 0; i < count; i++)
            {
                data[i] = wave(i / (float)SampleRate) * (1 - (i / (float)count)) * 0.5f;
            }

            var clip = AudioClip.Create("sfx", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
