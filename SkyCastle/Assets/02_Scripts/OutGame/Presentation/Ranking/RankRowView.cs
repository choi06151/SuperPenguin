using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>순위표의 한 줄. 1등은 금색, 내 줄은 하늘색이다.</summary>
    public sealed class RankRowView : MonoBehaviour, IRankRow
    {
        [SerializeField] private Image _background;
        [SerializeField] private Text _rank;
        [SerializeField] private Text _name;
        [SerializeField] private Text _title;
        [SerializeField] private Text _record;
        [Tooltip("줄 전체를 덮는 버튼. 누르면 그 펭귄에게 놀러 간다")]
        [SerializeField] private Button _visit;
        [Tooltip("놀러 갈 수 있는 줄에만 보이는 > 표시")]
        [SerializeField] private GameObject _arrow;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _firstColor = new Color(0.95f, 0.76f, 0.31f);
        [SerializeField] private Color _mineColor = new Color(0.66f, 0.86f, 0.95f);

        /// <summary>줄을 눌렀다. 내 줄은 눌리지 않는다.</summary>
        public event Action Clicked;

        private void Awake() => _visit.onClick.AddListener(() => Clicked?.Invoke());

        public void Show(int rank, string nickname, string title, string record, bool isFirst, bool isMine)
        {
            gameObject.SetActive(true);
            _rank.text = rank.ToString();
            _name.text = nickname;
            _title.text = title;
            _record.text = record;
            _visit.enabled = !isMine;
            _arrow.SetActive(!isMine);
            _background.color = isFirst ? _firstColor : isMine ? _mineColor : _normalColor;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
