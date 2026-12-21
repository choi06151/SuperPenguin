using SkyCastle.Shared;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>머리를 맞았을 때의 공통 연출. 낙하물과 조력자가 함께 쓴다.</summary>
    public sealed class HeadStrike : MonoBehaviour
    {
        [SerializeField] private StudentHead _head;
        [SerializeField] private ImpactEffect _impact;

        private ISoundPlayer _sound;

        public void Initialize(ISoundPlayer sound) => _sound = sound;

        public void Strike(Vector3 worldPosition)
        {
            _head.Hit();
            _impact.Show(worldPosition);
            _sound.Play(SoundId.Bonk);
        }
    }
}
