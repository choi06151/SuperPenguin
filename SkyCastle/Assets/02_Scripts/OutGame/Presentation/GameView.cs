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
        [Tooltip("비행 중 화면 위의 표지판: 거리, 지금 지역(바뀌면 튄다), 그 아래 한 줄 알림")]
        [SerializeField] private GameObject _flightSign;
        [SerializeField] private Text _distance;
        [SerializeField] private Text _region;
        [SerializeField] private UiMotion _regionMotion;
        [SerializeField] private Text _notice;
        [Tooltip("착지한 뒤의 결과 영수증")]
        [SerializeField] private ResultView _result;
        [SerializeField] private AwardView _award;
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
        [Tooltip("다른 화면 요소 뒤에 깔린 터치 면. 대기 중에 무대의 것을 누른다")]
        [SerializeField] private BoardTouchView _stageTouch;
        [SerializeField] private FlapTouchView _flapTouch;
        [SerializeField] private ScrollRect _shopScroll;
        [SerializeField] private GameObject _shop;
        [Tooltip("내 돈과 최고 거리 칸. 날아가는 동안과 다른 펭귄에게 놀러 갔을 때 숨긴다")]
        [SerializeField] private GameObject[] _wallet;
        [SerializeField] private GameObject _ending;
        [SerializeField] private Button _endingClose;
        [Tooltip("돈 칸(동전이 들어올 때 튄다), 날아가는 동전, 새 지역 이름")]
        [SerializeField] private UiMotion _moneyMotion;
        [SerializeField] private CoinRainView _coins;
        [SerializeField] private BannerView _banner;
        [Tooltip("점프대를 타며 얻은 이점을 펭귄 옆에 띄우는 글씨")]
        [SerializeField] private BonusPopups _bonuses;
        [Tooltip("비행 중 화면 아래에 보이는 구간 막대")]
        [SerializeField] private ZoneGauge _distanceGauge;
        [Tooltip("돈이 올라가는 소리만 내는 자리")]
        [SerializeField] private AudioSource _audio;
        [Tooltip("효과음 자리들. 소리마다 높이가 달라서 자리를 나눠, 울리던 소리의 높이가 바뀌지 않게 한다")]
        [SerializeField] private AudioSource[] _voices;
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
        [Tooltip("속도 단계가 오를 때")]
        [SerializeField] private AudioClip _boomSound;
        [SerializeField] private AudioClip _upgradeSound;
        [Tooltip("버튼 / 조각·파츠 붙이기 / 떼기 / 안 되는 일")]
        [SerializeField] private AudioClip _tapSound;
        [SerializeField] private AudioClip _placeSound;
        [SerializeField] private AudioClip _removeSound;
        [SerializeField] private AudioClip _denySound;
        [Tooltip("제트 분사 / 구름 튕기기 / 하늘에서 돈 줍기")]
        [SerializeField] private AudioClip _jetSound;
        [SerializeField] private AudioClip _cloudSound;
        [SerializeField] private AudioClip _moneySound;
        [Tooltip("파츠를 지나갈 때: 얼음 터널 / 대포 / 자석 / 풍선 / 확성기")]
        [SerializeField] private AudioClip _tunnelSound;
        [SerializeField] private AudioClip _cannonSound;
        [SerializeField] private AudioClip _magnetSound;
        [SerializeField] private AudioClip _balloonSound;
        [SerializeField] private AudioClip _hornSound;
        [Tooltip("풍덩 소리만 남기고 조용히 쉬었다가 돈이 올라가기 시작할 때까지의 시간(초)")]
        [SerializeField] private float _countDelay = 0.4f;
        [Tooltip("돈이 올라가는 데 걸리는 시간(초)")]
        [SerializeField] private float _countSeconds = 1.4f;
        [Tooltip("띠리리링: 올라가는 동안 소리를 내는 간격(초)")]
        [SerializeField] private float _tickInterval = 0.07f;

        private int _nextVoice;
        private AudioClip _lastClip;
        private float _lastSoundAt;

        public AudioClip SpeedSound => _speedSound;
        public AudioClip SpringSound => _springSound;
        public AudioClip SpinSound => _spinSound;
        public AudioClip FlapSound => _flapSound;
        public AudioClip LoopSound => _loopSound;
        public AudioClip FailSound => _failSound;
        public AudioClip LandmarkSound => _landmarkSound;
        public AudioClip MealSound => _mealSound;
        public AudioClip BoomSound => _boomSound;
        public AudioClip UpgradeSound => _upgradeSound;
        public AudioClip TapSound => _tapSound;
        public AudioClip PlaceSound => _placeSound;
        public AudioClip RemoveSound => _removeSound;
        public AudioClip DenySound => _denySound;
        public AudioClip JetSound => _jetSound;
        public AudioClip CloudSound => _cloudSound;
        public AudioClip MoneySound => _moneySound;
        public AudioClip TunnelSound => _tunnelSound;
        public AudioClip CannonSound => _cannonSound;
        public AudioClip MagnetSound => _magnetSound;
        public AudioClip BalloonSound => _balloonSound;
        public AudioClip HornSound => _hornSound;
        public ZoneGauge DistanceGauge => _distanceGauge;
        public ShopCardView[] Cards => _cards;
        public ShopTabView[] Tabs => _tabs;
        public PartCardView[] PartCards => _partCards;
        public PartCardView[] ShapeCards => _shapeCards;

        /// <summary>파츠를 끌고 있다 / 놓았다 / 붙인 파츠를 눌렀다. 위치는 화면 좌표.</summary>
        public event Action<string, Vector2> PartDragged;
        public event Action<string, Vector2> PartDropped;
        /// <summary>파츠·점프대 카드를 톡 눌렀다.</summary>
        public event Action<string> PartTapped;
        public event Action<Vector2> BoardClicked;
        /// <summary>발사를 기다리는 동안 무대를 눌렀다.</summary>
        public event Action<Vector2> StageClicked;
        /// <summary>화면 이동 화살표를 눌렀다. -1 왼쪽, 1 오른쪽.</summary>
        public event Action<int> PanRequested;
        /// <summary>날아가는 동안 화면을 눌렀다.</summary>
        public event Action FlapRequested;

        public void Bind(Action launch, Action<string, float> buy, Action<string, float> charging, Action<string> selectCategory)
        {
            foreach (var tab in _tabs)
            {
                tab.Bind(category =>
                {
                    Tap();
                    selectCategory(category);
                });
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
                card.Tapped += c => PartTapped?.Invoke(c.PartId);
            }

            _flapTouch.Pressed += () => FlapRequested?.Invoke();
            _boardTouch.Clicked += position => BoardClicked?.Invoke(position);
            _stageTouch.Clicked += position => StageClicked?.Invoke(position);

            foreach (var button in new[] { _panLeft, _panRight, _launch, _endingClose })
            {
                button.onClick.AddListener(Tap);
            }

            _panLeft.onClick.AddListener(() => PanRequested?.Invoke(-1));
            _panRight.onClick.AddListener(() => PanRequested?.Invoke(1));
            _launch.onClick.AddListener(() => launch());
            _endingClose.onClick.AddListener(() => _ending.SetActive(false));
            foreach (var card in _cards)
            {
                card.Bind(buy, charging);
            }
        }

        /// <summary>잠깐 쉰 뒤 돈이 from에서 to까지 띠리리링 하며 올라간다. 처음엔 빠르고 끝에서 느려진다.</summary>
        public async Awaitable CountMoneyAsync(double from, double to, string best, Func<double, string> format)
        {
            ShowWallet(format(from), best);
            await Awaitable.WaitForSecondsAsync(_countDelay, destroyCancellationToken);
            _coins.Play();
            var nextTick = 0f;
            var ticks = 0;
            for (var t = 0f; t < 1; t += Time.deltaTime / _countSeconds)
            {
                var eased = 1 - (1 - t) * (1 - t) * (1 - t);
                ShowWallet(format(from + Math.Floor((to - from) * eased)), best);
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
            ArrangeShop(parts ? _partCards.Length : shape ? _shapeCards.Length : 0);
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

        private const int DragRows = 2;
        private const int MinDragColumns = 4;

        private GridLayoutGroup _grid;
        private Vector2 _cardCell;
        private int _cardColumns;

        /// <summary>끌어 놓는 카드(파츠·점프대) dragCards장은 두 줄에 나눠 좁게 놓아 스크롤 없이 한 화면에 들어가게 한다. 0이면 강화 카드의 칸 크기.</summary>
        private void ArrangeShop(int dragCards)
        {
            if (_grid == null)
            {
                _grid = _shopScroll.content.GetComponent<GridLayoutGroup>();
                _cardCell = _grid.cellSize;
                _cardColumns = _grid.constraintCount;
            }

            if (dragCards == 0)
            {
                _grid.constraintCount = _cardColumns;
                _grid.cellSize = _cardCell;
                return;
            }

            var area = _shopScroll.viewport.rect;
            var columns = Mathf.Max(MinDragColumns, Mathf.CeilToInt((float)dragCards / DragRows));
            var width = area.width - _grid.padding.horizontal - _grid.spacing.x * (columns - 1);
            var height = area.height - _grid.padding.vertical - _grid.spacing.y * (DragRows - 1);
            _grid.constraintCount = columns;
            _grid.cellSize = new Vector2(Mathf.Floor(width / columns), Mathf.Min(_cardCell.y, Mathf.Floor(height / DragRows)));
        }

        /// <summary>화면 좌표가 배치 터치 면(슬라이드가 보이는 영역) 안인가. 카드를 목록 위에서 놓으면 취소로 본다.</summary>
        public bool IsOverBoard(Vector2 screenPoint) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_boardTouch.transform, screenPoint, null);

        /// <summary>새 지역에 들어섰다.</summary>
        public void ShowBanner(string text) => _banner.Show(text);

        /// <summary>새 칭호를 상장으로 알린다.</summary>
        public void ShowAward(string title, string reason) => _award.Show(title, reason);

        /// <summary>착지했다. 표지판을 치우고 영수증과 내 지갑을 보여 준다.</summary>
        public void ShowResult(string distance, string money, bool isRecord,
            System.Collections.Generic.IEnumerable<(string Reason, string Value)> lines, string note)
        {
            _flightSign.SetActive(false);
            _bonuses.Clear();
            ShowWallet(true);
            _result.Show(distance, money, isRecord, lines, note);
        }

        public void ScrollShopToTop() => _shopScroll.verticalNormalizedPosition = 1;

        public void ShowWallet(string money, string best)
        {
            _money.text = money;
            _best.text = best;
        }

        /// <summary>비행 중의 거리와 지역. notice는 그 아래 한 줄 알림이고 없으면 빈 글자다.</summary>
        public void ShowDistance(string distance, string region, string notice)
        {
            _flightSign.SetActive(true);
            _distance.text = distance;
            _notice.text = notice;
            if (_region.text != region)
            {
                _region.text = region;
                _regionMotion.Punch();
            }
        }

        /// <summary>공중에 떠 있는 동안에만 날갯짓 터치를 받는다.</summary>
        public void SetFlapping(bool flapping)
        {
            _flapTouch.gameObject.SetActive(flapping);
            _distanceGauge.gameObject.SetActive(flapping);
        }

        /// <summary>효과음을 낸다. 같은 소리가 한순간에 겹치면(칭호와 새 상품을 함께 알릴 때 등) 한 번만 낸다.</summary>
        public void PlaySound(AudioClip clip, float pitch = 1)
        {
            const float Together = 0.05f;
            if (clip == _lastClip && Time.unscaledTime - _lastSoundAt < Together)
            {
                return;
            }

            _lastClip = clip;
            _lastSoundAt = Time.unscaledTime;
            var voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Length; // 다 차면 가장 오래된 소리를 끊는다
            voice.clip = clip;
            voice.pitch = pitch;
            voice.Play();
        }

        private void Tap() => PlaySound(_tapSound);

        /// <summary>펭귄 옆에 보너스를 적은 종이를 붙인다.</summary>
        public void ShowBonus(string text, Color paper) => _bonuses.Show(text, paper);

        public void ShowMessage(string message) => _message.text = message;

        /// <summary>날아가는 동안에는 상점과 발사 버튼을 숨긴다.</summary>
        public void SetFlying(bool flying)
        {
            _shop.SetActive(!flying);
            _stageTouch.gameObject.SetActive(!flying);
            _banner.Hide();
            _award.Hide();
            _bonuses.Clear();
            _panLeft.gameObject.SetActive(!flying);
            _panRight.gameObject.SetActive(!flying);
            _flightSign.SetActive(false);
            _result.Hide();
            ShowWallet(!flying);
            if (flying)
            {
                _message.text = "";
            }
        }

        /// <summary>놀러 간 동안에는 상점과 내 지갑을 숨기고, 무대를 누르거나 좌우로 둘러보는 것만 남긴다.</summary>
        public void SetVisiting(bool visiting)
        {
            SetFlying(visiting);
            _stageTouch.gameObject.SetActive(true);
            _panLeft.gameObject.SetActive(true);
            _panRight.gameObject.SetActive(true);
        }

        private void ShowWallet(bool visible)
        {
            foreach (var item in _wallet)
            {
                item.SetActive(visible);
            }
        }

        /// <summary>거리 1등이 되었다.</summary>
        public void ShowFirstPlace() => _ending.SetActive(true);
    }
}
