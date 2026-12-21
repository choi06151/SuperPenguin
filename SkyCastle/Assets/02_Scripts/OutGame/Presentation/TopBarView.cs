using System;
using SkyCastle.Domain;
using SkyCastle.Shared;
using SkyCastle.UseCases;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>재화, 합격권, 수능 카운트다운.</summary>
    public sealed class TopBarView : MonoBehaviour
    {
        private const float MockExamCooldown = 30;

        [SerializeField] private Text _money;
        [SerializeField] private Text _intel;
        [SerializeField] private Text _university;
        [SerializeField] private Text _countdown;
        [SerializeField] private Image _progress;
        [SerializeField] private Button _mockExam;
        [SerializeField] private Text _mockExamLabel;
        [SerializeField] private Button _ranking;

        private GameState _state;
        private ExamService _exam;
        private float _barWidth;
        private float _cooldown;

        public void Initialize(GameState state, ExamService exam, Action mockExam, Action ranking)
        {
            _state = state;
            _exam = exam;
            _barWidth = ((RectTransform)_progress.transform.parent).rect.width;
            _mockExam.onClick.AddListener(() =>
            {
                _cooldown = MockExamCooldown;
                mockExam();
            });
            _ranking.onClick.AddListener(() => ranking());
        }

        private void Update()
        {
            if (_state == null)
            {
                return;
            }

            var player = _state.Player;
            _money.text = NumberFormat.Short(player.Money);
            _intel.text = NumberFormat.Short(player.Intel);
            UpdateUniversity(player.Intel);
            UpdateCountdown(_exam.TimeLeft);

            _cooldown -= Time.deltaTime;
            _mockExam.interactable = _cooldown <= 0;
            _mockExamLabel.text = _cooldown > 0 ? $"채점 중 {Mathf.CeilToInt(_cooldown)}" : "모의고사";
        }

        private void UpdateUniversity(long intel)
        {
            var current = _state.Catalog.UniversityFor(intel);
            var next = _state.Catalog.NextUniversity(intel);
            var ratio = 1f;
            if (next == null)
            {
                _university.text = $"{current.Name} 합격권!";
            }
            else
            {
                _university.text = $"{current.Name} → {next.Name} ({NumberFormat.Short(next.MinIntel)})";
                ratio = (intel - current.MinIntel) / (float)(next.MinIntel - current.MinIntel);
            }

            var bar = _progress.rectTransform;
            bar.sizeDelta = new Vector2(_barWidth * Mathf.Clamp01(ratio), bar.sizeDelta.y);
        }

        private void UpdateCountdown(TimeSpan left)
        {
            if (left <= TimeSpan.Zero)
            {
                _countdown.text = "재수 중\n(랭킹 미반영)";
            }
            else if (left.TotalDays >= 1)
            {
                _countdown.text = $"수능까지\nD-{(int)left.TotalDays} {left.Hours}시간";
            }
            else
            {
                _countdown.text = $"수능까지\n{(int)left.TotalHours:00}:{left.Minutes:00}:{left.Seconds:00}";
            }
        }
    }
}
