using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>착지한 뒤의 결과 영수증. 거리와 번 돈이 크게 있고, 그 까닭이 한 줄씩 찍혀 나온다.</summary>
    public sealed class ResultView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _distance;
        [SerializeField] private Text _money;
        [Tooltip("신기록일 때만 찍히는 도장")]
        [SerializeField] private UiMotion _record;
        [SerializeField] private ResultRowView[] _rows;
        [Tooltip("줄이 하나씩 찍히는 간격(초)")]
        [SerializeField] private float _rowSeconds = 0.13f;
        [Tooltip("맨 아래의 한마디. 없으면 숨는다")]
        [SerializeField] private Text _note;

        private readonly List<(string Reason, string Value)> _lines = new List<(string, string)>();
        private int _printed;
        private float _next;

        /// <summary>줄이 칸보다 많으면 뒤의 것은 적지 않는다.</summary>
        public void Show(string distance, string money, bool isRecord, IEnumerable<(string Reason, string Value)> lines, string note)
        {
            _distance.text = distance;
            _money.text = money;
            _note.text = note;
            _note.gameObject.SetActive(note.Length > 0);
            _lines.Clear();
            _lines.AddRange(lines);
            _printed = 0;
            _next = _rowSeconds;
            foreach (var row in _rows)
            {
                row.Hide();
            }

            _root.SetActive(true);
            _record.gameObject.SetActive(isRecord);
            if (isRecord)
            {
                _record.Punch();
            }
        }

        public void Hide() => _root.SetActive(false);

        private void Update()
        {
            if (!_root.activeSelf || _printed >= Mathf.Min(_lines.Count, _rows.Length))
            {
                return;
            }

            _next -= Time.deltaTime;
            if (_next <= 0)
            {
                _next = _rowSeconds;
                _rows[_printed].Show(_lines[_printed].Reason, _lines[_printed].Value);
                _printed++;
            }
        }
    }
}
