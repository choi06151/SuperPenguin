using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>새 칭호를 받으면 위에서 툭 내려왔다가 다시 올라가는 상장. 누르는 것을 막지 않는다.</summary>
    public sealed class AwardView : MonoBehaviour
    {
        [SerializeField] private RectTransform _paper;
        [SerializeField] private Text _title;
        [SerializeField] private Text _reason;
        [Tooltip("내려오는 시간, 머무는 시간, 올라가는 시간(초)")]
        [SerializeField] private float _dropSeconds = 0.45f;
        [SerializeField] private float _holdSeconds = 2.6f;
        [SerializeField] private float _leaveSeconds = 0.3f;
        [Tooltip("화면 위로 숨는 거리")]
        [SerializeField] private float _travel = 760f;
        [Tooltip("내려와서 대롱거리는 각도와 빠르기")]
        [SerializeField] private float _swing = 5f;
        [SerializeField] private float _swingSpeed = 9f;

        private Vector2 _home;
        private float _time;

        private void Awake() => _home = _paper.anchoredPosition;

        public void Show(string title, string reason)
        {
            _title.text = title;
            _reason.text = reason;
            _time = 0;
            gameObject.SetActive(true);
            Place();
        }

        public void Hide() => gameObject.SetActive(false);

        private void Update()
        {
            _time += Time.deltaTime;
            if (_time >= _dropSeconds + _holdSeconds + _leaveSeconds)
            {
                Hide();
                return;
            }

            Place();
        }

        private void Place()
        {
            var drop = Mathf.Clamp01(_time / _dropSeconds) - 1;
            var landed = 1 + 2.7f * drop * drop * drop + 1.7f * drop * drop; // 조금 지나쳤다가 제자리로
            var leave = Mathf.Clamp01((_time - _dropSeconds - _holdSeconds) / _leaveSeconds);
            _paper.anchoredPosition = _home + Vector2.up * (_travel * (1 - landed + leave * leave));
            _paper.localRotation = Quaternion.Euler(0, 0, _swing * Mathf.Exp(-2.2f * _time) * Mathf.Sin(_time * _swingSpeed));
        }
    }
}
