using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>상점의 탭과 카드. 파츠·점프대 카드를 끄는 동안 손가락을 따라다니는 그림도 맡는다.</summary>
    public sealed class ShopView : MonoBehaviour, IShopView, IBoardTouch
    {
        private const int DragRows = 2;
        private const int MinDragColumns = 4;

        [Tooltip("상점 전체. 날아가는 동안과 놀러 갔을 때 숨긴다")]
        [SerializeField] private GameObject _root;
        [SerializeField] private SoundBoard _sounds;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private ShopTabView[] _tabs;
        [SerializeField] private ShopCardView[] _upgradeCards;
        [SerializeField] private PartCardView[] _partCards;
        [SerializeField] private PartCardView[] _pieceCards;
        [Tooltip("끄는 동안 손가락을 따라다니는 그림")]
        [SerializeField] private RectTransform _ghost;
        [SerializeField] private Image _ghostImage;
        [Tooltip("파츠·점프대 탭에서 무대를 덮는 터치 면")]
        [SerializeField] private BoardTouchView _boardTouch;

        private GridLayoutGroup _grid;
        private Vector2 _cardCell;
        private int _cardColumns;

        public IReadOnlyList<IShopTab> Tabs => _tabs;
        public IReadOnlyList<IUpgradeCard> UpgradeCards => _upgradeCards;
        public IReadOnlyList<IPartCard> PartCards => _partCards;
        public IReadOnlyList<IPartCard> PieceCards => _pieceCards;

        public event Action<string> CategorySelected;
        public event Action<string, float> BuyRequested;
        public event Action<string, float> Charging;
        public event Action<string, Vector2> CardDragged;
        public event Action<string, Vector2> CardDropped;
        public event Action<string> CardTapped;
        public event Action<Vector2> BoardClicked;

        private void Awake()
        {
            _grid = _scroll.content.GetComponent<GridLayoutGroup>();
            _cardCell = _grid.cellSize;
            _cardColumns = _grid.constraintCount;
            _boardTouch.Clicked += position => BoardClicked?.Invoke(position);
            foreach (var tab in _tabs)
            {
                tab.Bind(category =>
                {
                    _sounds.Play(SoundId.Tap);
                    CategorySelected?.Invoke(category);
                });
            }

            foreach (var card in _upgradeCards)
            {
                card.Bind((id, charge) => BuyRequested?.Invoke(id, charge), (id, charge) => Charging?.Invoke(id, charge));
            }

            foreach (var card in _partCards.Concat(_pieceCards))
            {
                card.DragStarted += PickUp;
                card.Dragging += Drag;
                card.Dropped += Drop;
                card.Tapped += c => CardTapped?.Invoke(c.ItemId);
            }
        }

        public void SetOpen(bool isOpen) => _root.SetActive(isOpen);

        public void ScrollToTop() => _scroll.verticalNormalizedPosition = 1;

        public bool IsOverBoard(Vector2 screenPoint) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_boardTouch.transform, screenPoint, null);

        /// <summary>끌어 놓는 카드(파츠·점프대) dragCards장은 두 줄에 나눠 좁게 놓아 스크롤 없이 한 화면에 들어가게 한다. 0이면 강화 카드의 칸 크기.</summary>
        public void Arrange(int dragCards)
        {
            _boardTouch.gameObject.SetActive(dragCards > 0);
            if (dragCards == 0)
            {
                _grid.constraintCount = _cardColumns;
                _grid.cellSize = _cardCell;
                return;
            }

            var area = _scroll.viewport.rect;
            var columns = Mathf.Max(MinDragColumns, Mathf.CeilToInt((float)dragCards / DragRows));
            var width = area.width - _grid.padding.horizontal - _grid.spacing.x * (columns - 1);
            var height = area.height - _grid.padding.vertical - _grid.spacing.y * (DragRows - 1);
            _grid.constraintCount = columns;
            _grid.cellSize = new Vector2(Mathf.Floor(width / columns), Mathf.Min(_cardCell.y, Mathf.Floor(height / DragRows)));
        }

        private void PickUp(PartCardView card, Vector2 position)
        {
            _sounds.Play(SoundId.Tap);
            _ghostImage.sprite = card.Icon;
            _ghostImage.transform.localRotation = card.IconRotation;
            _ghost.gameObject.SetActive(true);
            _ghost.position = position;
        }

        private void Drag(PartCardView card, Vector2 position)
        {
            _ghost.position = position;
            CardDragged?.Invoke(card.ItemId, position);
        }

        private void Drop(PartCardView card, Vector2 position)
        {
            _ghost.gameObject.SetActive(false);
            CardDropped?.Invoke(card.ItemId, position);
        }
    }
}
