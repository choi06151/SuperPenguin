using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>착지할 때 튀는 물방울·흙. 켜지는 순간 바깥으로 솟았다가 떨어지며 사라진다.</summary>
    public sealed class SplashEffect : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] _drops;
        [SerializeField] private float _seconds = 0.9f;
        [SerializeField] private float _rise = 7f;
        [SerializeField] private float _gravity = 18f;

        private Vector3[] _homes;
        private float _time;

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
                _drops[i].transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.1f, t * 3);
                _drops[i].enabled = t < 1 && height > -0.5f;
            }
        }
    }
}
