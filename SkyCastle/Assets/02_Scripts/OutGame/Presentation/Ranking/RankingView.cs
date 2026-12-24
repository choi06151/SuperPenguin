using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>순위표 창과, 홈 화면에서 내 순위를 보여 주며 창을 여는 버튼.</summary>
    public sealed class RankingView : MonoBehaviour, IRankingView
    {
        [SerializeField] private Button _open;
        [SerializeField] private Text _badge;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _close;
        [SerializeField] private RankRowView[] _rows;
        [Tooltip("목록 아래에 늘 보이는 내 줄")]
        [SerializeField] private RankRowView _mine;
        [Tooltip("내 줄 대신 보이는 안내(로그인 안 함, 불러오지 못함)")]
        [SerializeField] private Text _notice;
        [Tooltip("제목 아래의 한 줄 안내")]
        [SerializeField] private Text _hint;
        [SerializeField] private ScrollRect _scroll;
        [Tooltip("홈 화면에 있는 동안 순위를 다시 읽는 간격(초)")]
        [SerializeField] private float _refreshSeconds = 20;

        public IReadOnlyList<IRankRow> Rows => _rows;
        public IRankRow Mine => _mine;
        public float RefreshSeconds => _refreshSeconds;
        public bool IsOpen => _panel.activeSelf;

        /// <summary>순위표를 열었다.</summary>
        public event Action Opened;
        /// <summary>닫기 버튼을 눌렀다.</summary>
        public event Action Closed;
        /// <summary>목록에서 위에서 몇 번째(0부터) 줄을 눌렀다.</summary>
        public event Action<int> RowClicked;

        private void Awake()
        {
            _open.onClick.AddListener(() =>
            {
                _panel.SetActive(true);
                Opened?.Invoke();
            });
            _close.onClick.AddListener(() =>
            {
                _panel.SetActive(false);
                Closed?.Invoke();
            });
            for (var i = 0; i < _rows.Length; i++)
            {
                var index = i;
                _rows[i].Clicked += () => RowClicked?.Invoke(index);
            }
        }

        public void ScrollToTop() => _scroll.verticalNormalizedPosition = 1;

        public void ShowBadge(string text) => _badge.text = text;

        public void ShowHint(string text) => _hint.text = text;

        public void ShowNotice(string text) => _notice.text = text;

        /// <summary>날아가거나 놀러 간 동안에는 순위 버튼을 숨긴다.</summary>
        public void SetAway(bool isAway)
        {
            _open.gameObject.SetActive(!isAway);
            if (isAway)
            {
                _panel.SetActive(false);
            }
        }
    }
}
