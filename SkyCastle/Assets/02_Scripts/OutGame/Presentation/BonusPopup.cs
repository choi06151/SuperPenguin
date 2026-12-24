using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>톡 튀어나왔다가 떠오르며 사라지는 글씨 하나.</summary>
    public sealed class BonusPopup : MonoBehaviour
    {
        [SerializeField] private Text _text;
        [Tooltip("글씨를 적은 종이. 글씨 크기에 맞춰 늘어난다")]
        [SerializeField] private Image _paper;
        [Tooltip("글씨 둘레의 여백")]
        [SerializeField] private Vector2 _padding = new Vector2(56, 34);
        [Tooltip("붙일 때마다 다르게 기우는 각도의 한계")]
        [SerializeField] private float _tilt = 4f;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private float _seconds = 1.3f;
        [Tooltip("튀어나오는 데 걸리는 시간과 그때 가장 커지는 배율")]
        [SerializeField] private float _popSeconds = 0.22f;
        [SerializeField] private float _popScale = 1.2f;
        [Tooltip("사라질 때까지 떠오르는 거리")]
        [SerializeField] private float _rise = 90f;

        private float _time;
        private Vector2 _from;
        private float _pushed;

        public Vector2 Size => ((RectTransform)transform).sizeDelta;

        public void SetText(string text, Color paper)
        {
            _text.text = text;
            _paper.color = paper;
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(_text.preferredWidth, _text.preferredHeight) + _padding;
            rect.localRotation = Quaternion.Euler(0, 0, Random.Range(-_tilt, _tilt));
        }

        public void Begin(Vector2 position)
        {
            _time = 0;
            _pushed = 0;
            _from = position;
            Place();
        }

        /// <summary>다 떠올랐을 때 처음 자리보다 높아지는 거리.</summary>
        public float Rise => _rise;

        /// <summary>글씨 위 끝의 높이.</summary>
        public float Top => Center + Size.y / 2;

        private float Center => _from.y + _pushed + _rise * Mathf.Clamp01(_time / _seconds);

        /// <summary>글씨 아래 끝이 bottom보다 낮으면 그 위로 밀려난다.</summary>
        public void PushAbove(float bottom) => _pushed += Mathf.Max(0, bottom - (Center - Size.y / 2));

        /// <summary>한 프레임 움직인다. 다 사라졌으면 false.</summary>
        public bool Tick()
        {
            _time += Time.deltaTime;
            Place();
            return _time < _seconds;
        }

        private void Place()
        {
            var t = Mathf.Clamp01(_time / _seconds);
            ((RectTransform)transform).anchoredPosition = new Vector2(_from.x, Center);
            var pop = Mathf.Clamp01(_time / _popSeconds);
            transform.localScale = Vector3.one * (pop < 0.5f ? Mathf.Lerp(0.3f, _popScale, pop * 2) : Mathf.Lerp(_popScale, 1, pop * 2 - 1));
            _group.alpha = 1 - Mathf.InverseLerp(0.7f, 1, t);
        }
    }
}
