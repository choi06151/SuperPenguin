using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>빠를 때 지나온 자리에 남는 펭귄 잔상. 무대(부모)가 뒤로 흐르면 잔상도 같이 흐른다.</summary>
    public sealed class AfterImage : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _source;
        [SerializeField] private SpriteRenderer[] _images;
        [SerializeField] private float _interval = 0.05f;
        [SerializeField] private float _seconds = 0.3f;
        [SerializeField] private Color _color = new Color(0.55f, 0.85f, 1f, 0.5f);

        private float _next;
        private int _index;
        private float _speed;
        private Color _tint;

        private void Awake() => _tint = _color;

        /// <summary>속도 단계에 맞춰 잔상 색을 바꾼다. 투명도는 그대로다.</summary>
        public void Tint(Color color) => _tint = color;

        /// <summary>speed 0~1. 빠를수록 진하다.</summary>
        public void Show(float speed) => _speed = speed;

        public void Clear()
        {
            _speed = 0;
            _tint = _color;
            foreach (var image in _images)
            {
                image.enabled = false;
            }
        }

        private void LateUpdate()
        {
            foreach (var image in _images)
            {
                if (!image.enabled)
                {
                    continue;
                }

                var color = image.color;
                color.a -= _color.a * Time.deltaTime / _seconds;
                image.color = color;
                image.enabled = color.a > 0;
            }

            _next -= Time.deltaTime;
            if (_speed <= 0.05f || _next > 0 || !_source.enabled || !_source.gameObject.activeInHierarchy)
            {
                return;
            }

            _next = _interval;
            var ghost = _images[_index++ % _images.Length];
            var source = _source.transform;
            ghost.sprite = _source.sprite;
            ghost.transform.SetPositionAndRotation(source.position, source.rotation);
            ghost.transform.localScale = source.lossyScale;
            ghost.color = new Color(_tint.r, _tint.g, _tint.b, _color.a * Mathf.Lerp(0.5f, 1, _speed));
            ghost.enabled = true;
        }
    }
}
