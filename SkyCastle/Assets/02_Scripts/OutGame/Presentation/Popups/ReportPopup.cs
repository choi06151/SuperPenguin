using System;
using SkyCastle.Domain;
using SkyCastle.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>수능 성적표.</summary>
    public sealed class ReportPopup : MonoBehaviour
    {
        [SerializeField] private Text _headline;
        [SerializeField] private Text _detail;
        [SerializeField] private Button _showRanking;
        [SerializeField] private Button _retake;

        public void Initialize(Action showRanking)
        {
            _showRanking.onClick.AddListener(() => showRanking());
            _retake.onClick.AddListener(() => gameObject.SetActive(false));
        }

        public void Show(RankEntry record, string fallbackUniversity)
        {
            _headline.text = $"{record?.University ?? fallbackUniversity} 합격!";
            _detail.text = record != null
                ? $"전국 {record.Rank}등  |  지능 {NumberFormat.Short(record.Intel)}"
                : "수능 전 기록이 없어 참고용입니다";
            gameObject.SetActive(true);
        }
    }
}
