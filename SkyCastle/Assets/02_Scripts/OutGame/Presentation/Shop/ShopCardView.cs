using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>
    /// 씬에 놓인 강화 카드. 상품은 Item Id로 지정한다.
    /// 톡 누르면 하나를 사고, 꾹 누르면 게이지가 차서 손을 떼는 순간 찬 만큼 한꺼번에 산다. 누른 채 카드 밖으로 나가서 떼면 사지 않는다.
    /// </summary>
    public sealed class ShopCardView : MonoBehaviour, IUpgradeCard, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private string _itemId;
        [SerializeField] private Text _title;
        [SerializeField] private Text _level;
        [SerializeField] private Text _effect;
        [SerializeField] private Text _cost;
        [Tooltip("살 수 있는지에 따라 카드의 종이와 가격표를 바꾼다")]
        [SerializeField] private CardLook _look;
        [SerializeField] private Button _button;
        [Tooltip("카드가 든 목록. 게이지가 차기 전에 끌면 목록을 굴린다")]
        [SerializeField] private ScrollRect _list;
        [Tooltip("살 수 있을 때 까딱이고, 사면 통 튄다")]
        [SerializeField] private UiMotion _motion;
        [Header("꾹 누르기")]
        [Tooltip("카드 전체를 덮는 게이지. 오른쪽을 가려서 찬 만큼만 보인다")]
        [SerializeField] private RectMask2D _gauge;
        [SerializeField] private Image _fill;
        [SerializeField] private Color _fillColor = new Color(0.95f, 0.76f, 0.31f);
        [SerializeField] private Color _fullColor = new Color(0.64f, 0.85f, 0.5f);
        [Tooltip("게이지가 나타나기까지, 그 뒤 꽉 차기까지 걸리는 시간(초)")]
        [SerializeField] private float _chargeDelay = 0.2f;
        [SerializeField] private float _chargeSeconds = 1f;

        private Action<string, float> _charging;
        private PointerEventData _pointer; // 게이지를 채우고 있는 손가락. 떼거나 목록을 굴리면 null
        private float _pressedAt;
        private float _charge;
        private bool _scrolling;

        public string ItemId => _itemId;

        /// <summary>둘 다 상품과 게이지(0~1)를 준다. buy는 손을 뗐을 때, charging은 게이지가 차는 동안과 취소되어 0이 되었을 때 부른다.</summary>
        public void Bind(Action<string, float> buy, Action<string, float> charging)
        {
            _charging = charging;
            // 클릭은 OnPointerUp 바로 뒤, OnEndDrag 앞에 온다. 카드 밖에서 떼면 오지 않는다.
            _button.onClick.AddListener(() =>
            {
                if (_scrolling)
                {
                    return;
                }

                var charge = _charge;
                SetCharge(0);
                _motion.Punch();
                buy(_itemId, charge);
            });
            SetCharge(0);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pointer = eventData;
            _pressedAt = Time.unscaledTime;
            _scrolling = false;
            SetCharge(0);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pointer = null;
            if (_charge > 0 && !IsOver(eventData))
            {
                Cancel();
            }
        }

        // 끌기를 목록이 바로 받으면 입력 모듈이 카드에서 손을 뗀 것으로 처리해 게이지가 끊긴다. 카드가 받아서 필요할 때만 넘긴다.
        public void OnInitializePotentialDrag(PointerEventData eventData) => _list.OnInitializePotentialDrag(eventData);

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_charge > 0)
            {
                return; // 차는 동안 손가락이 조금 움직이는 것은 무시한다
            }

            _pointer = null;
            _scrolling = true;
            _list.OnBeginDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_scrolling)
            {
                _list.OnDrag(eventData);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_scrolling)
            {
                _scrolling = false;
                _list.OnEndDrag(eventData);
            }
        }

        private void OnDisable()
        {
            _pointer = null;
            _scrolling = false;
            SetCharge(0);
        }

        private void Update()
        {
            if (_pointer == null || !_button.interactable || _charge >= 1)
            {
                return;
            }

            var charge = Mathf.Clamp01((Time.unscaledTime - _pressedAt - _chargeDelay) / _chargeSeconds);
            if (charge <= 0)
            {
                return;
            }

            SetCharge(charge);
            _charging(_itemId, charge);
            if (charge >= 1)
            {
                _motion.Punch();
            }
        }

        private void Cancel()
        {
            SetCharge(0);
            _charging(_itemId, 0);
        }

        private bool IsOver(PointerEventData eventData)
        {
            var over = eventData.pointerCurrentRaycast.gameObject;
            return over != null && over.transform.IsChildOf(transform);
        }

        private void SetCharge(float charge)
        {
            _charge = charge;
            _gauge.gameObject.SetActive(charge > 0);
            _gauge.padding = new Vector4(0, 0, ((RectTransform)_gauge.transform).rect.width * (1 - charge), 0);
            _fill.color = charge >= 1 ? _fullColor : _fillColor;
        }

        public void SetVisible(bool isVisible) => gameObject.SetActive(isVisible);

        /// <summary>새로 열린 상품이면 NEW 딱지를 붙인다.</summary>
        public void SetNew(bool isNew) => _look.SetNew(isNew);

        /// <summary>아직 열리지 않았다. condition은 여는 조건.</summary>
        public void ShowLocked(string condition)
        {
            _title.text = "???";
            _effect.text = condition;
            _look.ShowLocked();
            SetEnabled(false);
        }

        public void Show(string title, string level, string effect, string cost, bool isAffordable)
        {
            _title.text = title;
            _level.text = level;
            _effect.text = effect;
            _cost.text = cost;
            _look.Show(isAffordable);
            SetEnabled(isAffordable);
        }

        private void SetEnabled(bool enabled)
        {
            _button.interactable = enabled;
            _motion.Active = enabled;
        }
    }
}
