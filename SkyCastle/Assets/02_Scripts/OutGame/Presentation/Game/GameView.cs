using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>게임 화면의 뼈대: 안내글, 발사와 화면 이동 버튼, 결과. 상점·비행 표지판·지갑은 각자의 뷰가 맡고, 여기서는 언제 보일지만 정한다.</summary>
    public sealed class GameView : MonoBehaviour, IGameView
    {
        [SerializeField] private ShopView _shop;
        [SerializeField] private FlightView _flight;
        [SerializeField] private WalletView _wallet;
        [SerializeField] private SoundBoard _sounds;
        [SerializeField] private Text _message;
        [Tooltip("새 지역 이름")]
        [SerializeField] private BannerView _banner;
        [SerializeField] private AwardView _award;
        [Tooltip("착지한 뒤의 결과 영수증")]
        [SerializeField] private ResultView _result;
        [SerializeField] private Button _launch;
        [Tooltip("점프대를 만들 때 화면을 왼쪽/오른쪽으로 옮기는 화살표 버튼")]
        [SerializeField] private Button _panLeft;
        [SerializeField] private Button _panRight;
        [Tooltip("다른 화면 요소 뒤에 깔린 터치 면. 대기 중에 무대의 것을 누른다")]
        [SerializeField] private BoardTouchView _stageTouch;
        [SerializeField] private GameObject _ending;
        [SerializeField] private Button _endingClose;

        public event Action LaunchRequested;
        public event Action<int> PanRequested;
        public event Action<Vector2> StageClicked;

        private void Awake()
        {
            foreach (var button in new[] { _panLeft, _panRight, _launch, _endingClose })
            {
                button.onClick.AddListener(() => _sounds.Play(SoundId.Tap));
            }

            _panLeft.onClick.AddListener(() => PanRequested?.Invoke(-1));
            _panRight.onClick.AddListener(() => PanRequested?.Invoke(1));
            _launch.onClick.AddListener(() => LaunchRequested?.Invoke());
            _endingClose.onClick.AddListener(() => _ending.SetActive(false));
            _stageTouch.Clicked += position => StageClicked?.Invoke(position);
        }

        public void ShowMessage(string message) => _message.text = message;

        public void ShowBanner(string text) => _banner.Show(text);

        public void ShowAward(string title, string reason) => _award.Show(title, reason);

        public void ShowFirstPlace() => _ending.SetActive(true);

        public void ShowResult(string distance, string money, bool isRecord, IEnumerable<(string Reason, string Value)> lines, string note)
        {
            _flight.Clear();
            _wallet.SetVisible(true);
            _result.Show(distance, money, isRecord, lines, note);
        }

        public void SetFlying(bool isFlying)
        {
            _shop.SetOpen(!isFlying);
            _wallet.SetVisible(!isFlying);
            _flight.Clear();
            _banner.Hide();
            _award.Hide();
            _result.Hide();
            SetControls(!isFlying);
            if (isFlying)
            {
                _message.text = "";
            }
        }

        public void SetVisiting(bool isVisiting)
        {
            SetFlying(isVisiting);
            SetControls(true);
        }

        /// <summary>무대를 누르거나 좌우로 둘러볼 수 있는가.</summary>
        private void SetControls(bool isOn)
        {
            _stageTouch.gameObject.SetActive(isOn);
            _panLeft.gameObject.SetActive(isOn);
            _panRight.gameObject.SetActive(isOn);
        }
    }
}
