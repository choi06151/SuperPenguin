using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>빠를 때 펭귄을 감싸는 바람·불꽃·충격파. 나는 방향으로 돌고, 단계가 오르면 고리가 퍼진다.</summary>
    public sealed class SpeedAura : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private SpriteRenderer _ring;
        [SerializeField] private float _fps = 14f;
        [Tooltip("느릴 때와 빠를 때의 크기")]
        [SerializeField] private Vector2 _size = new Vector2(0.75f, 1.1f);
        [Tooltip("그림 가운데에서 펭귄이 들어갈 자리까지의 가로 거리(유닛)")]
        [SerializeField] private float _headX = 1.1f;
        [Tooltip("단계가 바뀔 때 부풀었다 줄어드는 정도와 시간(초)")]
        [SerializeField] private float _swell = 0.5f;
        [SerializeField] private float _swellSeconds = 0.3f;
        [Tooltip("고리가 퍼지는 크기와 시간(초)")]
        [SerializeField] private float _ringSize = 4f;
        [SerializeField] private float _ringSeconds = 0.4f;
        [Tooltip("나는 방향을 따라 도는 빠르기(1초에 도는 각도)")]
        [SerializeField] private float _turnSpeed = 540f;

        private SpeedTier _tier;
        private float _speed;
        private float _alpha;
        private float _angle;
        private float _changed = float.MaxValue;

        public void Clear()
        {
            _tier = null;
            _speed = _alpha = 0;
            _changed = float.MaxValue;
            _renderer.enabled = _ring.enabled = false;
        }

        /// <summary>새 단계가 되었다.</summary>
        public void Enter(SpeedTier tier, Vector2 direction)
        {
            if (_tier == null)
            {
                _angle = Angle(direction);
            }

            _tier = tier;
            _changed = 0;
            _ring.transform.position = transform.position;
            _ring.color = tier.LineColor;
        }

        /// <summary>at은 펭귄 몸 가운데, speed는 0~1. 0이면 사그라든다.</summary>
        public void Show(Vector3 at, Vector2 direction, float speed)
        {
            transform.position = at;
            _speed = speed;
            if (direction.sqrMagnitude > 1e-6f)
            {
                _angle = Mathf.MoveTowardsAngle(_angle, Angle(direction), _turnSpeed * Time.deltaTime);
            }
        }

        public void Fade() => _speed = 0;

        private static float Angle(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        private void LateUpdate()
        {
            if (_tier == null)
            {
                return;
            }

            _changed += Time.deltaTime;
            _alpha = Mathf.MoveTowards(_alpha, _speed > 0.02f ? 1 : 0, 6 * Time.deltaTime);
            _renderer.enabled = _alpha > 0.01f;
            _renderer.sprite = _tier.Frames[(int)(Time.time * _fps) % _tier.Frames.Length];
            _renderer.color = new Color(1, 1, 1, _alpha);
            var swell = 1 + _swell * Mathf.Clamp01(1 - _changed / _swellSeconds);
            var size = Mathf.Lerp(_size.x, _size.y, _speed) * swell;
            transform.rotation = Quaternion.Euler(0, 0, _angle);
            _renderer.transform.localScale = new Vector3(size, size, 1);
            _renderer.transform.localPosition = new Vector3(-_headX * size, 0, 0);

            var t = _changed / _ringSeconds;
            _ring.enabled = t < 1;
            if (_ring.enabled)
            {
                var radius = _ringSize * (1 - (1 - t) * (1 - t));
                _ring.transform.localScale = new Vector3(radius, radius, 1);
                var color = _ring.color;
                color.a = 1 - t;
                _ring.color = color;
            }
        }
    }
}
