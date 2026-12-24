using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>하늘에 떠 있는 해의 얼굴. 누르면 화들짝 놀라고, 더 누르면 간지러워서 몸을 흔든다. 자리는 ZoneBackdrop이 정한다.</summary>
    public sealed class SunFace : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [Tooltip("평소 / 놀란 / 간지러운 얼굴")]
        [SerializeField] private Sprite _rest;
        [SerializeField] private Sprite _awake;
        [SerializeField] private Sprite _tickled;
        [Tooltip("표정이 이어지는 시간(초), 커지는 비율, 흔들리는 각도와 빠르기")]
        [SerializeField] private float _seconds = 1f;
        [SerializeField] private float _swell = 0.12f;
        [SerializeField] private float _sway = 9f;
        [SerializeField] private float _swaySpeed = 26f;

        private Sprite _face;
        private float _left;
        private Vector3 _scale;

        /// <summary>해가 떠 있는가. 다른 높이 구간의 배경이면 아니다.</summary>
        public bool IsUp => _renderer.sprite == _rest || _renderer.sprite == _awake || _renderer.sprite == _tickled;

        /// <summary>그림의 가운데.</summary>
        public Vector3 Center => _renderer.bounds.center;

        /// <summary>눌렸다. 놀란 얼굴이 남아 있을 때 또 누르면 간지러워한다. 간지러워하면 true.</summary>
        public bool Poke()
        {
            if (_left <= 0)
            {
                _scale = transform.localScale;
                _face = _awake;
            }
            else
            {
                _face = _tickled;
            }

            _left = _seconds;
            return _face == _tickled;
        }

        private void LateUpdate()
        {
            if (_left <= 0)
            {
                return;
            }

            _left -= Time.deltaTime;
            if (!IsUp)
            {
                _left = 0; // 높이 구간이 바뀌어 다른 그림이 되었다. 크기는 ZoneBackdrop이 이미 정했다
                transform.localRotation = Quaternion.identity;
                return;
            }

            var ratio = Mathf.Clamp01(_left / _seconds);
            var sway = _face == _tickled ? _sway * ratio * Mathf.Sin(_left * _swaySpeed) : 0;
            _renderer.sprite = _left > 0 ? _face : _rest;
            transform.localRotation = Quaternion.Euler(0, 0, sway);
            transform.localScale = _scale * (1 + _swell * ratio * ratio);
        }
    }
}
