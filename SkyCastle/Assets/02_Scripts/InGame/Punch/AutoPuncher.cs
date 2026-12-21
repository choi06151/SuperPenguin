using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>파워가 기계 단계에 이르면 스스로 친다.</summary>
    public sealed class AutoPuncher : MonoBehaviour
    {
        public const int MachinePowerLevel = 25;
        private const float Interval = 1.5f;

        private IStageStats _stats;
        private Puncher _puncher;
        private float _timer;

        public void Initialize(IStageStats stats, Puncher puncher)
        {
            _stats = stats;
            _puncher = puncher;
        }

        private void Update()
        {
            if (_stats == null || _stats.PowerLevel < MachinePowerLevel)
            {
                return;
            }

            _timer += Time.deltaTime;
            if (_timer >= Interval)
            {
                _timer = 0;
                _puncher.Punch();
            }
        }
    }
}
