using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>게임 화면의 글자와 버튼.</summary>
    public sealed class GameView : MonoBehaviour
    {
        [SerializeField] private Text _money;
        [SerializeField] private Text _best;
        [SerializeField] private Text _distance;
        [SerializeField] private Text _message;
        [SerializeField] private Button _launch;
        [Tooltip("점프대를 만들 때 화면을 왼쪽/오른쪽으로 옮기는 화살표 버튼")]
        [SerializeField] private Button _panLeft;
        [SerializeField] private Button _panRight;
        [SerializeField] private ShopCardView[] _cards;
        [SerializeField] private ShopTabView[] _tabs;
        [SerializeField] private PartCardView[] _partCards;
        [SerializeField] private PartCardView[] _shapeCards;
        [SerializeField] private RectTransform _ghost;
        [SerializeField] private Image _ghostImage;
        [SerializeField] private BoardTouchView _boardTouch;
        [SerializeField] private FlapTouchView _flapTouch;
        [SerializeField] private ScrollRect _shopScroll;
        [SerializeField] private GameObject _shop;
        [SerializeField] private GameObject _ending;
        [SerializeField] private Button _endingClose;
        [Tooltip("돈 칸(동전이 들어올 때 튄다), 날아가는 동전, 새 지역 이름")]
        [SerializeField] private UiMotion _moneyMotion;
        [SerializeField] private CoinRainView _coins;
        [SerializeField] private BannerView _banner;
        [SerializeField] private AudioSource _audio;
        [SerializeField] private AudioClip _coin;
        [Tooltip("파츠를 지나갈 때 나는 소리: 가속 고리 / 스프링 / 회전 문")]
        [SerializeField] private AudioClip _speedSound;
        [SerializeField] private AudioClip _springSound;
        [SerializeField] private AudioClip _spinSound;
        [Tooltip("날갯짓 / 루프 성공 / 루프 실패 / 기물에 꽂힘 / 밥 먹기")]
        [SerializeField] private AudioClip _flapSound;
        [SerializeField] private AudioClip _loopSound;
        [SerializeField] private AudioClip _failSound;
        [SerializeField] private AudioClip _landmarkSound;
        [SerializeField] private AudioClip _mealSound;
        [Tooltip("돈이 올라가는 데 걸리는 시간(초)")]
        [SerializeField] private float _countSeconds = 1.4f;
        [Tooltip("띠리리링: 올라가는 동안 소리를 내는 간격(초)")]
        [SerializeField] private float _tickInterval = 0.07f;

        public AudioClip SpeedSound => _speedSound;
        public AudioClip SpringSound => _springSound;
        public AudioClip SpinSound => _spinSound;
        public AudioClip FlapSound => _flapSound;
        public AudioClip LoopSound => _loopSound;
        public AudioClip FailSound => _failSound;
        public AudioClip LandmarkSound => _landmarkSound;
        public AudioClip MealSound => _mealSound;
        public ShopCardView[] Cards => _cards;
        public ShopTabView[] Tabs => _tabs;
        public PartCardView[] PartCards => _partCards;
        public PartCardView[] ShapeCards => _shapeCards;

        /// <summary>파츠를 끌고 있다 / 놓았다 / 붙인 파츠를 눌렀다. 위치는 화면 좌표.</summary>
        public event Action<string, Vector2> PartDragged;
        public event Action<string, Vector2> PartDropped;
        public event Action<Vector2> BoardClicked;
        /// <summary>화면 이동 화살표를 눌렀다. -1 왼쪽, 1 오른쪽.</summary>
        public event Action<int> PanRequested;
        /// <summary>날아가는 동안 화면을 눌렀다.</summary>
        public event Action FlapRequested;

        public void Bind(Action launch, Action<string> buy, Action<string> selectCategory)
        {
            foreach (var tab in _tabs)
            {
                tab.Bind(selectCategory);
            }

            foreach (var card in AllDragCards())
            {
                card.DragStarted += (c, position) =>
                {
                    _ghostImage.sprite = c.Icon;
                    _ghostImage.transform.localRotation = c.IconRotation;
                    _ghost.gameObject.SetActive(true);
                    _ghost.position = position;
                };
                card.Dragging += (c, position) =>
                {
                    _ghost.position = position;
                    PartDragged?.Invoke(c.PartId, position);
                };
                card.Dropped += (c, position) =>
                {
                    _ghost.gameObject.SetActive(false);
                    PartDropped?.Invoke(c.PartId, position);
                };
            }

            _flapTouch.Pressed += () => FlapRequested?.Invoke();
            _boardTouch.Clicked += position => BoardClicked?.Invoke(position);

            _panLeft.onClick.AddListener(() => PanRequested?.Invoke(-1));
            _panRight.onClick.AddListener(() => PanRequested?.Invoke(1));
            _launch.onClick.AddListener(() => launch());
            _endingClose.onClick.AddListener(() => _ending.SetActive(false));
            foreach (var card in _cards)
            {
                card.Bind(buy);
            }
        }

        /// <summary>돈이 from에서 to까지 띠리리링 하며 올라간다. 처음엔 빠르고 끝에서 느려진다.</summary>
        public async Awaitable CountMoneyAsync(long from, long to, string best, Func<long, string> format)
        {
            _coins.Play();
            var nextTick = 0f;
            var ticks = 0;
            for (var t = 0f; t < 1; t += Time.deltaTime / _countSeconds)
            {
                var eased = 1 - (1 - t) * (1 - t) * (1 - t);
                ShowWallet(format(from + (long)((to - from) * (double)eased)), best);
                if (t >= nextTick)
                {
                    nextTick = t + _tickInterval / _countSeconds;
                    _audio.pitch = Mathf.Min(2.2f, 0.9f + ticks * 0.06f); // 소리가 점점 높아진다
                    _audio.PlayOneShot(_coin);
                    _moneyMotion.Punch();
                    ticks++;
                }

                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            ShowWallet(format(to), best);
            _audio.pitch = 2.4f;
            _audio.PlayOneShot(_coin); // 마지막 '띵'
        }

        private System.Collections.Generic.IEnumerable<PartCardView> AllDragCards()
        {
            foreach (var card in _partCards)
            {
                yield return card;
            }

            foreach (var card in _shapeCards)
            {
                yield return card;
            }
        }

        /// <summary>파츠·점프대 탭이 열려 있을 때만 해당 카드와 배치 터치 면이 켜진다.</summary>
        public void ShowBuildPanels(bool parts, bool shape)
        {
            ArrangeShop(shape);
            _boardTouch.gameObject.SetActive(parts || shape);
            foreach (var card in _partCards)
            {
                card.gameObject.SetActive(parts);
            }

            foreach (var card in _shapeCards)
            {
                card.gameObject.SetActive(shape);
            }
        }

        private GridLayoutGroup _grid;
        private Vector2 _cardCell;
        private int _cardColumns;
        private GridLayoutGroup.Constraint _cardConstraint;

        private const int CompactColumns = 5;

        /// <summary>점프대 조각은 9장이라 한 줄에 다섯 장씩 좁게 놓아 한 화면에 들어가게 한다. 다른 탭은 원래 칸 크기.</summary>
        private void ArrangeShop(bool compact)
        {
            _grid = _grid != null ? _grid : _shopScroll.content.GetComponent<GridLayoutGroup>();
            if (_grid == null)
            {
                return;
            }

            if (_cardColumns == 0)
            {
                _cardCell = _grid.cellSize;
                _cardColumns = _grid.constraintCount;
                _cardConstraint = _grid.constraint;
            }

            if (compact)
            {
                var width = _shopScroll.viewport.rect.width - _grid.padding.left - _grid.padding.right - _grid.spacing.x * (CompactColumns - 1);
                _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                _grid.constraintCount = CompactColumns;
                var height = Mathf.Floor((_shopScroll.viewport.rect.height - _grid.padding.top - _grid.padding.bottom - _grid.spacing.y) / 2);
                _grid.cellSize = new Vector2(Mathf.Floor(width / CompactColumns), Mathf.Min(_cardCell.y, height));
            }
            else
            {
                _grid.constraint = _cardConstraint;
                _grid.constraintCount = _cardColumns;
                _grid.cellSize = _cardCell;
            }

            foreach (var card in _shapeCards)
            {
                card.SetCompact(compact);
            }
        }

        /// <summary>화면 좌표가 배치 터치 면(슬라이드가 보이는 영역) 안인가. 카드를 목록 위에서 놓으면 취소로 본다.</summary>
        public bool IsOverBoard(Vector2 screenPoint) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_boardTouch.transform, screenPoint, null);

        /// <summary>새 지역에 들어섰다.</summary>
        public void ShowBanner(string text) => _banner.Show(text);

        public void ClearDistance() => _distance.text = "";

        public void ScrollShopToTop() => _shopScroll.verticalNormalizedPosition = 1;

        public void ShowWallet(string money, string best)
        {
            _money.text = money;
            _best.text = best;
        }

        public void ShowDistance(string text) => _distance.text = text;

        /// <summary>공중에 떠 있는 동안에만 날갯짓 터치를 받는다.</summary>
        public void SetFlapping(bool flapping) => _flapTouch.gameObject.SetActive(flapping);

        public void PlaySound(AudioClip clip, float pitch = 1)
        {
            _audio.pitch = pitch;
            _audio.PlayOneShot(clip);
        }

        public void ShowMessage(string message) => _message.text = message;

        /// <summary>날아가는 동안에는 상점과 발사 버튼을 숨긴다.</summary>
        public void SetFlying(bool flying)
        {
            _shop.SetActive(!flying);
            _banner.Hide();
            _panLeft.gameObject.SetActive(!flying);
            _panRight.gameObject.SetActive(!flying);
            if (flying)
            {
                _message.text = "";
            }
            else
            {
                _distance.text = "";
            }
        }

        public void ShowEnding() => _ending.SetActive(true);
    }
}
