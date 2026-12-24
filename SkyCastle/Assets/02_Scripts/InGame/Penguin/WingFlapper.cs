using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>날아가는 동안 펼치는 날개. 날갯짓할 때마다 크게 내리친다.</summary>
    public sealed class WingFlapper : MonoBehaviour
    {
        [Tooltip("몸 뒤와 앞의 날개. 날개 그림의 가운데가 어깨다")]
        [SerializeField] private Transform _back;
        [SerializeField] private Transform _front;
        [Tooltip("펼치고 있을 때, 치켜들 때, 내리칠 때의 각도")]
        [SerializeField] private float _restAngle = 10f;
        [SerializeField] private float _raisedAngle = 65f;
        [SerializeField] private float _loweredAngle = -70f;
        [SerializeField] private float _seconds = 0.2f;
        [Tooltip("날갯짓 연습 처음과 끝의 날개 크기")]
        [SerializeField] private Vector2 _size = new Vector2(0.75f, 1.7f);
        [Tooltip("가만히 활공할 때 살랑거리는 각도와 빠르기")]
        [SerializeField] private float _idleAngle = 6f;
        [SerializeField] private float _idleSpeed = 9f;

        private float _time = float.MaxValue;

        /// <summary>progress 0~1. 클수록 날개가 크다.</summary>
        public void SetSize(float progress)
        {
            var size = Mathf.Lerp(_size.x, _size.y, progress);
            transform.localScale = new Vector3(size, size, 1);
        }

        public void Spread(bool open)
        {
            _time = float.MaxValue;
            gameObject.SetActive(open);
        }

        public void Flap() => _time = 0;

        private void Update()
        {
            _time += Time.deltaTime;
            var angle = _restAngle + _idleAngle * Mathf.Sin(Time.time * _idleSpeed);
            if (_time < _seconds)
            {
                var t = _time / _seconds;
                angle = t < 0.25f
                    ? Mathf.Lerp(_restAngle, _raisedAngle, t * 4)
                    : t < 0.6f
                        ? Mathf.Lerp(_raisedAngle, _loweredAngle, (t - 0.25f) / 0.35f)
                        : Mathf.Lerp(_loweredAngle, _restAngle, (t - 0.6f) / 0.4f);
            }

            // 날개는 왼쪽(등 쪽)으로 뻗은 그림이라, 끝을 올리려면 시계 방향으로 돌린다.
            _back.localRotation = Quaternion.Euler(0, 0, -angle - 12);
            _front.localRotation = Quaternion.Euler(0, 0, -angle);
        }
    }
}
