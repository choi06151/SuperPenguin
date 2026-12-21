using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>쿨타임을 관리하고 타격을 알린다.</summary>
    public sealed class Puncher : MonoBehaviour
    {
        private IStageStats _stats;
        private float _cooldown;

        public event Action Punched;

        public void Initialize(IStageStats stats) => _stats = stats;

        public void TryPunch()
        {
            if (_cooldown > 0)
            {
                return;
            }

            _cooldown = _stats.PunchCooldown;
            Punch();
        }

        /// <summary>쿨타임과 무관한 타격 (기계).</summary>
        public void Punch() => Punched?.Invoke();

        private void Update() => _cooldown -= Time.deltaTime;
    }
}
