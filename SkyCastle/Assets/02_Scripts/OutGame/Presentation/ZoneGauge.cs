using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>
    /// 비행 중 지금 어느 구간인지 보여 주는 막대. 구간마다 칸 하나이고, 최고 기록 자리에 별이 있다.
    /// 구간은 끝없이 이어지므로 칸 수만큼씩 끊어서 지금 속한 묶음만 보여 준다.
    /// </summary>
    public sealed class ZoneGauge : MonoBehaviour
    {
        [SerializeField] private RectTransform _bar;
        [SerializeField] private RectTransform _marker;
        [SerializeField] private RectTransform _best;
        [SerializeField] private Image[] _cells;
        [Tooltip("구간 그림 번호 순서의 칸 색")]
        [SerializeField] private Color[] _colors;
        [SerializeField] private Text _label;
        [Tooltip("글 길이에 맞춰 늘고 주는 라벨 종이")]
        [SerializeField] private RectTransform _labelPaper;
        [SerializeField] private float _labelPadding = 48;
        [Tooltip("아직 닿지 않은 칸의 투명도")]
        [Range(0, 1)] [SerializeField] private float _dim = 0.35f;

        /// <summary>position과 best는 구간 번호(정수 부분)와 구간 안의 위치(소수 부분)다. artOf는 구간 번호를 그림 번호로 바꾼다.</summary>
        public void Show(double position, double best, Func<int, int> artOf, string label)
        {
            var first = (int)(position / _cells.Length) * _cells.Length;
            Place(_marker, position - first);
            Place(_best, best - first);
            for (var i = 0; i < _cells.Length; i++)
            {
                var color = _colors[Mathf.Clamp(artOf(first + i), 0, _colors.Length - 1)];
                color.a = position >= first + i ? 1 : _dim;
                _cells[i].color = color;
            }

            if (_label.text == label)
            {
                return;
            }

            _label.text = label;
            _labelPaper.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _label.preferredWidth + _labelPadding);
        }

        private void Place(RectTransform item, double cell)
        {
            var position = item.anchoredPosition;
            position.x = _bar.rect.width * (Mathf.Clamp01((float)(cell / _cells.Length)) - 0.5f);
            item.anchoredPosition = position;
        }
    }
}
