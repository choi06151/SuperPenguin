using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>다른 펭귄의 무대에 놀러 갔을 때의 화면. 위에는 이름표, 아래에는 강화 목록과 버튼이 있다.</summary>
    public sealed class VisitView : MonoBehaviour, IVisitView
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _name;
        [SerializeField] private Text _record;
        [Tooltip("강화마다 한 칸. 기획 데이터의 순서대로 채운다")]
        [SerializeField] private Text[] _gear;
        [Tooltip("아직 없는 강화 칸의 진하기")]
        [Range(0, 1)] [SerializeField] private float _faded = 0.4f;
        [Tooltip("점프대 칸 수와 파츠 수")]
        [SerializeField] private Text _track;
        [SerializeField] private Button _back;
        [Tooltip("순위표에서 한 줄 위 / 아래 펭귄에게 간다")]
        [SerializeField] private Button _upper;
        [SerializeField] private Button _lower;

        public int GearCount => _gear.Length;

        public event Action BackRequested;
        /// <summary>순위표에서 -1은 윗줄, 1은 아랫줄.</summary>
        public event Action<int> StepRequested;

        private void Awake()
        {
            _back.onClick.AddListener(() => BackRequested?.Invoke());
            _upper.onClick.AddListener(() => StepRequested?.Invoke(-1));
            _lower.onClick.AddListener(() => StepRequested?.Invoke(1));
        }

        public void Show(string nickname, string record)
        {
            _root.SetActive(true);
            _name.text = nickname;
            _record.text = record;
        }

        public void Hide() => _root.SetActive(false);

        public void ShowRecord(string text) => _record.text = text;

        /// <summary>index번째 강화 칸. 아직 없는 강화는 흐리게 적는다.</summary>
        public void ShowGear(int index, string text, bool isOwned)
        {
            _gear[index].text = text;
            var color = _gear[index].color;
            color.a = isOwned ? 1 : _faded;
            _gear[index].color = color;
        }

        public void ShowTrack(string text) => _track.text = text;

        public void ShowSteps(bool hasUpper, bool hasLower)
        {
            _upper.interactable = hasUpper;
            _lower.interactable = hasLower;
        }
    }
}
