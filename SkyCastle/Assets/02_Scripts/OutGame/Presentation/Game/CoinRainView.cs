using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>번 돈이 동전이 되어 펭귄 자리에서 위쪽 돈 칸으로 차례로 날아간다.</summary>
    public sealed class CoinRainView : MonoBehaviour
    {
        [SerializeField] private RectTransform[] _coins;
        [SerializeField] private RectTransform _target;
        [Tooltip("동전이 튀어나오는 자리(화면 가운데 기준)와 흩어지는 폭")]
        [SerializeField] private Vector2 _from = new Vector2(0, -250);
        [SerializeField] private float _spread = 220f;
        [SerializeField] private float _flySeconds = 0.6f;
        [Tooltip("첫 동전부터 마지막 동전까지 출발하는 시간(초)")]
        [SerializeField] private float _span = 0.7f;

        private Vector2[] _scatter;
        private float _time = float.MaxValue;

        public void Play()
        {
            _scatter ??= new Vector2[_coins.Length];
            for (var i = 0; i < _coins.Length; i++)
            {
                _scatter[i] = _from + Random.insideUnitCircle * _spread;
            }

            _time = 0;
        }

        private void Awake() => Hide();

        private void Update()
        {
            if (_time > _span + _flySeconds)
            {
                return;
            }

            _time += Time.deltaTime;
            Vector2 target = ((RectTransform)transform).InverseTransformPoint(_target.position);
            for (var i = 0; i < _coins.Length; i++)
            {
                var t = (_time - _span * i / _coins.Length) / _flySeconds;
                var visible = t > 0 && t < 1;
                _coins[i].gameObject.SetActive(visible);
                if (!visible)
                {
                    continue;
                }

                var spot = Vector2.Lerp(_from, _scatter[i], Mathf.Clamp01(t * 3)); // 흩어졌다가 모인다
                _coins[i].anchoredPosition = Vector2.Lerp(spot, target, t * t * t);
                _coins[i].localScale = new Vector3(Mathf.Cos(t * 14), 1, 1) * Mathf.Lerp(1.1f, 0.6f, t);
            }
        }

        private void Hide()
        {
            foreach (var coin in _coins)
            {
                coin.gameObject.SetActive(false);
            }
        }
    }
}
