using System;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>효과음 하나와 그 소리 파일.</summary>
    [Serializable]
    public sealed class SoundEntry
    {
        [SerializeField] private SoundId _id;
        [SerializeField] private AudioClip _clip;

        public SoundId Id => _id;
        public AudioClip Clip => _clip;
    }
}
