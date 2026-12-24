using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>구름 도약대 파츠를 지나온 펭귄이 땅에 닿는 순간 밑에서 받아 주는 구름. 눌렸다가 튕겨 올리고 제자리에 남아 뒤로 흘러간다.</summary>
    public sealed class CloudPad : MonoBehaviour
    {
        [Tooltip("땅에서 구름 가운데까지")]
        [SerializeField] private Vector2 _offset = new Vector2(0, 0.1f);
        [SerializeField] private float _squash = 0.6f;
        [SerializeField] private float _seconds = 0.5f;
        [SerializeField] private float _size = 1.3f;

        private float _time;

        public void Hide() => gameObject.SetActive(false);

        /// <summary>ground는 지금 화면에서 펭귄이 닿은 땅의 자리.</summary>
        public void Bounce(Vector3 ground)
        {
            gameObject.SetActive(true);
            transform.position = ground + (Vector3)_offset;
            _time = 0;
            Apply();
        }

        private void Update()
        {
            _time += Time.deltaTime;
            Apply();
        }

        private void Apply()
        {
            var t = Mathf.Clamp01(_time / _seconds);
            var push = _squash * (1 - t) * Mathf.Cos(t * Mathf.PI * 4);
            transform.localScale = new Vector3(1 + push * 0.6f, 1 - push, 1) * _size;
        }
    }
}
