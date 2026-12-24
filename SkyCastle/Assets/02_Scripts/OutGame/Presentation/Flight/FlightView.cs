using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>비행 중에만 보이는 화면: 거리 표지판, 구간 막대, 펭귄 옆에 붙는 보너스, 날갯짓 터치.</summary>
    public sealed class FlightView : MonoBehaviour, IFlightView
    {
        [Tooltip("비행 중 화면 위의 표지판: 거리, 지금 지역(바뀌면 튄다), 그 아래 한 줄 알림")]
        [SerializeField] private GameObject _sign;
        [SerializeField] private Text _distance;
        [SerializeField] private Text _region;
        [SerializeField] private UiMotion _regionMotion;
        [SerializeField] private Text _notice;
        [Tooltip("비행 중 화면 아래에 보이는 구간 막대")]
        [SerializeField] private ZoneGauge _gauge;
        [Tooltip("점프대를 타며 얻은 이점을 펭귄 옆에 띄우는 글씨")]
        [SerializeField] private BonusPopups _bonuses;
        [SerializeField] private FlapTouchView _flapTouch;

        /// <summary>날아가는 동안 화면을 눌렀다.</summary>
        public event Action FlapRequested;

        private void Awake() => _flapTouch.Pressed += () => FlapRequested?.Invoke();

        public void ShowDistance(string distance, string region, string notice)
        {
            _sign.SetActive(true);
            _distance.text = distance;
            _notice.text = notice;
            if (_region.text != region)
            {
                _region.text = region;
                _regionMotion.Punch();
            }
        }

        public void ShowGauge(double position, double best, Func<int, int> artOf, string label) => _gauge.Show(position, best, artOf, label);

        public void ShowBonus(string text, Color paper) => _bonuses.Show(text, paper);

        /// <summary>공중에 떠 있는 동안에만 날갯짓 터치를 받는다.</summary>
        public void SetFlapping(bool isFlapping)
        {
            _flapTouch.gameObject.SetActive(isFlapping);
            _gauge.gameObject.SetActive(isFlapping);
        }

        /// <summary>표지판과 붙어 있던 보너스를 치운다.</summary>
        public void Clear()
        {
            _sign.SetActive(false);
            _bonuses.Clear();
        }
    }
}
