using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>착지할 때 튀는 물방울·흙. 켜지는 순간 바깥으로 솟았다가 떨어지며 사라진다.</summary>
    public sealed class SplashEffect : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] _drops;
        [Tooltip("바다에서는 물방울, 땅에서는 흙덩이가 튄다")]
        [SerializeField] private Sprite _water;
        [SerializeField] private Sprite _dirt;
        [Tooltip("흙덩이의 가장 작은 크기와 가장 큰 크기, 도는 빠르기(초당 각도)")]
        [SerializeField] private Vector2 _dirtSize = new Vector2(0.4f, 1f);
        [SerializeField] private float _dirtSpin = 420f;
        [SerializeField] private float _seconds = 0.9f;
        [SerializeField] private float _rise = 7f;
        [SerializeField] private float _gravity = 18f;

        private Vector3[] _homes;
        private float _time;
        private bool _wet = true;

        /// <summary>at에서 튀긴다. wet이면 물방울, 아니면 흙덩이.</summary>
        public void Play(Vector3 at, bool wet)
        {
            _wet = wet;
            foreach (var drop in _drops)
            {
                drop.sprite = wet ? _water : _dirt;
            }

            transform.position = at;
            gameObject.SetActive(false); // 처음부터 다시
            gameObject.SetActive(true);
        }

        private void OnEnable()
        {
            _time = 0;
            if (_homes == null)
            {
                _homes = new Vector3[_drops.Length];
                for (var i = 0; i < _drops.Length; i++)
                {
                    _homes[i] = _drops[i].transform.localPosition;
                }
            }

            Place();
        }

        private void Update()
        {
            _time += Time.deltaTime;
            Place();
        }

        private void Place()
        {
            var t = Mathf.Clamp01(_time / _seconds);
            for (var i = 0; i < _drops.Length; i++)
            {
                var home = _homes[i];
                var height = home.y * 0.3f + _rise * (0.6f + 0.4f * home.y) * _time - _gravity * _time * _time / 2;
                _drops[i].transform.localPosition = new Vector3(home.x * (0.3f + 2.2f * _time), height, home.z);
                var odd = Mathf.Repeat(i * 0.618f + 0.2f, 1); // 덩이마다 다르게
                _drops[i].transform.localScale = Vector3.one * (_wet ? Mathf.Lerp(0.35f, 0.8f, t * 3) : Mathf.Lerp(_dirtSize.x, _dirtSize.y, odd));
                _drops[i].transform.localRotation = Quaternion.Euler(0, 0, _wet ? 0 : 360 * odd + _dirtSpin * (odd - 0.5f) * 2 * _time);
                _drops[i].enabled = t < 1 && height > -0.5f;
            }
        }
    }
}
