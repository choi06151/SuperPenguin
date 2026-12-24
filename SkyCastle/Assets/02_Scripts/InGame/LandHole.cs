using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 펭귄이 머리부터 처박힌 구멍(바다에서는 물보라 고리). 구멍은 펭귄 뒤에 그리고,
    /// 앞쪽 테두리 아래로 내려간 몸은 마스크가 가려서 땅속으로 들어간 것처럼 보인다.
    /// </summary>
    public sealed class LandHole : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _picture;
        [SerializeField] private Sprite _ground;
        [SerializeField] private Sprite _water;
        [SerializeField] private SpriteMask _mask;
        [Tooltip("뚫리며 벌어지는 시간(초)과 넘치게 벌어지는 정도")]
        [SerializeField] private float _seconds = 0.28f;
        [SerializeField] private float _overshoot = 0.35f;
        [Tooltip("몸집이 가장 클 때 구멍이 커지는 배율")]
        [SerializeField] private float _widest = 1.6f;

        private float _size = 1;
        private float _time;

        /// <summary>at에 구멍을 뚫는다. bulk는 펭귄의 몸집(0~1).</summary>
        public void Open(Vector3 at, bool wet, float bulk)
        {
            _picture.sprite = wet ? _water : _ground;
            _size = Mathf.Lerp(1, _widest, bulk);
            _time = 0;
            transform.position = at;
            _mask.enabled = true;
            gameObject.SetActive(true);
            Place();
        }

        /// <summary>펭귄이 빠져나왔다. 구멍만 남기고 더는 가리지 않는다.</summary>
        public void Release() => _mask.enabled = false;

        public void Close() => gameObject.SetActive(false);

        private void Update()
        {
            _time += Time.deltaTime;
            Place();
        }

        private void Place()
        {
            var t = Mathf.Clamp01(_time / _seconds);
            var size = _size * (Mathf.Lerp(0.5f, 1, t) + _overshoot * Mathf.Sin(t * Mathf.PI));
            transform.localScale = new Vector3(size, Mathf.Lerp(size, _size, 0.5f), 1);
        }
    }
}
