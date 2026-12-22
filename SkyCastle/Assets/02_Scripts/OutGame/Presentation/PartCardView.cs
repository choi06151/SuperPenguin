using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>
    /// 파츠·점프대 조각 목록의 카드. 그림과 이름을 보여 주고, 끌어서 슬라이드 위에 놓는다.
    /// 목록이 한 화면보다 길면 빨리 끌 때는 목록이 스크롤되고, 잠깐 누른 채 끌면 카드가 집힌다.
    /// </summary>
    public sealed class PartCardView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private string _partId;
        [SerializeField] private Image _icon;
        [SerializeField] private Text _name;
        [SerializeField] private Text _cost;
        [Tooltip("목록이 스크롤될 때, 이 시간(초) 이상 누른 뒤 끌어야 카드가 집힌다")]
        [SerializeField] private float _holdSeconds = 0.18f;

        private ScrollRect _scroll;
        private float _pressedAt;
        private bool _scrolling;

        public string PartId => _partId;
        public Sprite Icon => _icon.sprite;
        public Quaternion IconRotation => _icon.transform.localRotation;

        public event Action<PartCardView, Vector2> DragStarted;
        public event Action<PartCardView, Vector2> Dragging;
        public event Action<PartCardView, Vector2> Dropped;

        public void Show(string title, string cost)
        {
            _name.text = title;
            _cost.text = cost;
        }

        private struct Placement
        {
            public Vector2 AnchorMin;
            public Vector2 AnchorMax;
            public Vector2 Pivot;
            public Vector2 Position;
            public Vector2 Size;
            public int FontSize;
            public bool BestFit;
        }

        private Placement[] _saved;
        private bool _compact;

        /// <summary>좁은 칸(한 줄에 여러 장)에 맞게 그림은 위, 이름·값은 아래로 다시 배치한다. false면 원래대로.</summary>
        public void SetCompact(bool compact)
        {
            if (compact == _compact)
            {
                return;
            }

            var rects = new[] { _icon.rectTransform, _name.rectTransform, _cost.rectTransform };
            var texts = new[] { null, _name, _cost };
            if (_saved == null)
            {
                _saved = new Placement[3];
                for (var i = 0; i < 3; i++)
                {
                    _saved[i] = new Placement
                    {
                        AnchorMin = rects[i].anchorMin, AnchorMax = rects[i].anchorMax, Pivot = rects[i].pivot,
                        Position = rects[i].anchoredPosition, Size = rects[i].sizeDelta,
                        FontSize = texts[i] != null ? texts[i].fontSize : 0, BestFit = texts[i] != null && texts[i].resizeTextForBestFit,
                    };
                }
            }

            _compact = compact;
            if (!compact)
            {
                for (var i = 0; i < 3; i++)
                {
                    var saved = _saved[i];
                    rects[i].anchorMin = saved.AnchorMin;
                    rects[i].anchorMax = saved.AnchorMax;
                    rects[i].pivot = saved.Pivot;
                    rects[i].anchoredPosition = saved.Position;
                    rects[i].sizeDelta = saved.Size;
                    if (texts[i] != null)
                    {
                        texts[i].fontSize = saved.FontSize;
                        texts[i].resizeTextForBestFit = saved.BestFit;
                    }
                }

                return;
            }

            Fit(rects[0], new Vector2(0.5f, 0.6f), new Vector2(0.5f, 1), new Vector2(54, -26), null);
            Fit(rects[1], new Vector2(0, 0.3f), new Vector2(1, 0.6f), new Vector2(-8, 0), _name);
            Fit(rects[2], new Vector2(0, 0.09f), new Vector2(1, 0.3f), new Vector2(-8, 0), _cost);
        }

        private static void Fit(RectTransform rect, Vector2 min, Vector2 max, Vector2 size, Text text)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            if (text != null)
            {
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 12;
                text.resizeTextMaxSize = 28;
            }
        }

        /// <summary>그림을 경사각만큼 눕힌다. 점프대 조각 카드는 같은 그림을 각도만 달리해 쓴다.</summary>
        public void SetIconAngle(float angle) => _icon.transform.localRotation = Quaternion.Euler(0, 0, angle);

        public void OnPointerDown(PointerEventData eventData) => _pressedAt = Time.unscaledTime;

        public void OnBeginDrag(PointerEventData eventData)
        {
            _scroll = _scroll != null ? _scroll : GetComponentInParent<ScrollRect>();
            _scrolling = IsScrollable() && Time.unscaledTime - _pressedAt < _holdSeconds;
            if (_scrolling)
            {
                _scroll.OnBeginDrag(eventData);
                return;
            }

            DragStarted?.Invoke(this, eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_scrolling)
            {
                _scroll.OnDrag(eventData);
                return;
            }

            Dragging?.Invoke(this, eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_scrolling)
            {
                _scroll.OnEndDrag(eventData);
                _scrolling = false;
                return;
            }

            Dropped?.Invoke(this, eventData.position);
        }

        private bool IsScrollable() =>
            _scroll != null && _scroll.viewport != null && _scroll.content != null
            && _scroll.content.rect.height > _scroll.viewport.rect.height + 40f;
    }
}
