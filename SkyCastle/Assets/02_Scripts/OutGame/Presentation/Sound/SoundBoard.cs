using System.Collections.Generic;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>화면의 효과음을 모아 두고 낸다.</summary>
    public sealed class SoundBoard : MonoBehaviour, ISoundPlayer
    {
        private const float Together = 0.05f; // 이만큼(초) 안에 같은 소리가 또 나면 겹친 것으로 본다

        [Tooltip("효과음 자리들. 소리마다 높이가 달라서 자리를 나눠, 울리던 소리의 높이가 바뀌지 않게 한다")]
        [SerializeField] private AudioSource[] _voices;
        [SerializeField] private SoundEntry[] _sounds;

        private readonly Dictionary<SoundId, AudioClip> _clips = new Dictionary<SoundId, AudioClip>();
        private int _nextVoice;
        private SoundId _lastId;
        private float _lastAt = float.NegativeInfinity;

        /// <summary>효과음을 낸다. 같은 소리가 한순간에 겹치면(칭호와 새 상품을 함께 알릴 때 등) 한 번만 낸다.</summary>
        public void Play(SoundId id, float pitch = 1)
        {
            if (id == _lastId && Time.unscaledTime - _lastAt < Together)
            {
                return;
            }

            _lastId = id;
            _lastAt = Time.unscaledTime;
            var voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Length; // 다 차면 가장 오래된 소리를 끊는다
            voice.clip = _clips[id];
            voice.pitch = pitch;
            voice.Play();
        }

        private void Awake()
        {
            foreach (var sound in _sounds)
            {
                _clips[sound.Id] = sound.Clip;
            }
        }
    }
}
