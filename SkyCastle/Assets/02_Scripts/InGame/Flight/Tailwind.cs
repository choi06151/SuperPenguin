using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>순풍 강화가 비행 중에 일정한 간격으로 확 부는 바람. 화면에서만 빨라지고 거리는 물리가 정한다.</summary>
    [Serializable]
    public sealed class Tailwind
    {
        [Tooltip("순풍이 확 부는 간격(초), 화면에서 앞으로 밀리는 거리(유닛), 그동안 빨라지는 비율, 잦아드는 시간(초)")]
        [SerializeField] private float _interval = 1.3f;
        [SerializeField] private float _push = 1.6f;
        [SerializeField] private float _haste = 0.8f;
        [SerializeField] private float _fade = 0.6f;

        private float _strength;
        private float _next;

        /// <summary>지금 빨라진 배율.</summary>
        public float Haste => 1 + _haste * _strength;

        /// <summary>지금 화면에서 앞으로 밀린 거리(유닛).</summary>
        public float Push => _push * Mathf.Sin(_strength * Mathf.PI);

        public void Begin()
        {
            _strength = 0;
            _next = _interval * 0.5f;
        }

        /// <summary>날아오른 지 played초. 불 때가 되었고 allowed면 불고 true를 돌려준다.</summary>
        public bool TryBlow(float played, bool allowed)
        {
            if (!allowed || played < _next)
            {
                return false;
            }

            _next = played + _interval;
            _strength = 1;
            return true;
        }

        public void Fade(float deltaTime) => _strength = Mathf.MoveTowards(_strength, 0, deltaTime / _fade);
    }
}
