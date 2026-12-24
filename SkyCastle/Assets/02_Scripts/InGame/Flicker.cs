using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>그림 몇 장을 번갈아 보여 일렁이는 것(제트 불꽃, 부는 바람). 정한 시간이 지나면 사그라든다.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] _renderers;
        [SerializeField] private Sprite[] _frames;
        [SerializeField] private float _fps = 16f;
        [Tooltip("켜지고 꺼지는 데 걸리는 시간(초)")]
        [SerializeField] private float _fadeSeconds = 0.15f;

        private float _left;
        private float _shown;

        public void Play(float seconds) => _left = seconds;

        public void Stop()
        {
            _left = _shown = 0;
            Apply();
        }

        private void Update()
        {
            _left -= Time.deltaTime;
            _shown = Mathf.MoveTowards(_shown, _left > 0 ? 1 : 0, Time.deltaTime / _fadeSeconds);
            Apply();
        }

        private void Apply()
        {
            foreach (var item in _renderers)
            {
                item.enabled = _shown > 0;
                item.sprite = _frames[(int)(Time.time * _fps) % _frames.Length];
            }

            transform.localScale = new Vector3(1, _shown, 1);
        }
    }
}
