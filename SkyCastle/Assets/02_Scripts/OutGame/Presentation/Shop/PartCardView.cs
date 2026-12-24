using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>
    /// 파츠·점프대 조각 목록의 카드. 그림과 이름을 보여 주고, 끌어서 슬라이드 위에 놓거나 톡 누른다.
    /// 목록은 한 화면에 다 들어가므로(ShopView가 칸을 맞춘다) 끌면 늘 카드가 집힌다.
    /// </summary>
    public sealed class PartCardView : MonoBehaviour, IPartCard, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        [SerializeField] private string _partId;
        [SerializeField] private Image _icon;
        [Tooltip("그림을 수직으로 세웠을 때의 크기 비율")]
        [SerializeField] private float _steepScale = 0.65f;
        [Tooltip("켜면 경사각으로 눕히지 않고 그림 그대로 보여 준다(각도가 이미 그려진 그림)")]
        [SerializeField] private bool _ownIcon;
        [Tooltip("누른 채 카드 너비의 이 비율보다 적게 움직였으면 끈 것이 아니라 톡 누른 것으로 본다")]
        [SerializeField] private float _tapSlip = 0.2f;
        [SerializeField] private Text _name;
        [Tooltip("이름 밑의 효과 한 줄. 점프대 조각은 비워 둔다")]
        [SerializeField] private Text _effect;
        [SerializeField] private Text _cost;
        [Tooltip("살 수 있는지에 따라 카드의 종이와 가격표를 바꾼다")]
        [SerializeField] private CardLook _look;

        private bool _locked;

        public string ItemId => _partId;
        public Sprite Icon => _icon.sprite;
        public Quaternion IconRotation => _icon.transform.localRotation;

        public event Action<PartCardView, Vector2> DragStarted;
        public event Action<PartCardView, Vector2> Dragging;
        public event Action<PartCardView, Vector2> Dropped;
        /// <summary>끌지 않고 톡 눌렀다.</summary>
        public event Action<PartCardView> Tapped;

        /// <summary>isAffordable이 false면 회색으로 보인다. 붙인 조각의 모양을 바꾸는 것은 무료라 회색이어도 끌 수 있다.</summary>
        public void Show(string title, string effect, string cost, bool isAffordable)
        {
            _locked = false;
            _look.Show(isAffordable);
            _name.text = title;
            _cost.text = cost;
            SetEffect(effect);
        }

        public void SetVisible(bool isVisible) => gameObject.SetActive(isVisible);

        /// <summary>새로 열린 상품이면 NEW 딱지를 붙인다.</summary>
        public void SetNew(bool isNew) => _look.SetNew(isNew);

        /// <summary>아직 열리지 않았다. 그림은 검은 그림자로만 보이고 끌 수 없다.</summary>
        public void ShowLocked(string condition)
        {
            _locked = true;
            _look.ShowLocked();
            _name.text = condition;
            SetEffect("");
        }

        private void SetEffect(string text)
        {
            if (_effect != null)
            {
                _effect.text = text;
            }
        }

        /// <summary>그림을 경사각만큼 눕힌다. 점프대 조각 카드는 같은 그림을 각도만 달리해 쓴다.</summary>
        public void SetIconAngle(float angle)
        {
            if (_ownIcon)
            {
                return;
            }

            _icon.transform.localRotation = Quaternion.Euler(0, 0, angle);
            _icon.transform.localScale = Vector3.one * Mathf.Lerp(1, _steepScale, Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad))); // 세울수록 줄여 카드를 넘지 않게 한다
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_locked && !eventData.dragging)
            {
                Tapped?.Invoke(this);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!_locked)
            {
                DragStarted?.Invoke(this, eventData.position);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_locked)
            {
                Dragging?.Invoke(this, eventData.position);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_locked)
            {
                Dropped?.Invoke(this, eventData.position);
                var card = (RectTransform)transform;
                if (Vector2.Distance(eventData.position, eventData.pressPosition) < card.rect.width * card.lossyScale.x * _tapSlip)
                {
                    Tapped?.Invoke(this); // 누르다가 손가락이 조금 미끄러진 것
                }
            }
        }
    }
}
