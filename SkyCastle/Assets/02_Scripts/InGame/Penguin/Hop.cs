using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>길 위로 한 번 뛰어올랐다가 내려오는 움직임.</summary>
    internal sealed class Hop
    {
        private readonly float _seconds;
        private float _time;
        private float _peak;
        private float _turn;

        /// <summary>seconds는 떠 있는 시간. 처음에는 땅에 있다.</summary>
        public Hop(float seconds)
        {
            _seconds = seconds;
            _time = seconds;
        }

        public bool IsOver => _time >= _seconds;

        /// <summary>지금 높이(유닛).</summary>
        public float Height { get; private set; }

        /// <summary>지금까지 앞으로 돈 각도(앞으로 돌면 -).</summary>
        public float Angle { get; private set; }

        /// <summary>peak유닛까지 뛰며 turn도만큼 앞으로 돈다.</summary>
        public void Begin(float peak, float turn)
        {
            _time = 0;
            _peak = peak;
            _turn = turn;
        }

        public void Step(float deltaTime)
        {
            _time += deltaTime;
            var t = Mathf.Clamp01(_time / _seconds);
            Angle = -_turn * Mathf.SmoothStep(0, 1, t);
            Height = _peak * 4 * t * (1 - t);
        }
    }
}
