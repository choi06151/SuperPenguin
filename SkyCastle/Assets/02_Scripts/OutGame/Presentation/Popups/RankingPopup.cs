using System.Text;
using SkyCastle.Domain;
using SkyCastle.Shared;
using SkyCastle.UseCases;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    public sealed class RankingPopup : MonoBehaviour
    {
        [SerializeField] private Text _title;
        [SerializeField] private Text _body;
        [SerializeField] private Button _close;

        private ProgressService _progress;
        private ExamService _exam;

        public void Initialize(ProgressService progress, ExamService exam)
        {
            _progress = progress;
            _exam = exam;
            _close.onClick.AddListener(() => gameObject.SetActive(false));
        }

        public async void Show()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling(); // 성적표 위에 띄운다
            _title.text = _exam.IsOver ? "수능 최종 석차" : "전국 랭킹";
            _body.supportRichText = false; // 닉네임에 태그가 있어도 그대로 보여준다
            _body.text = "불러오는 중...";

            try
            {
                var board = await _progress.LoadLeaderboardAsync();
                _body.fontSize = board.Top.Count > 12 ? 25 : 32;
                _body.text = Format(board);
            }
            catch (ServiceException exception)
            {
                _body.text = exception.Message;
            }
        }

        private static string Format(Leaderboard board)
        {
            var text = new StringBuilder();
            foreach (var entry in board.Top)
            {
                text.AppendLine(Line(entry));
            }

            if (board.Top.Count == 0)
            {
                text.AppendLine("아직 기록이 없습니다");
            }

            if (board.Me != null)
            {
                text.AppendLine().AppendLine("내 순위: " + Line(board.Me));
            }

            return text.ToString();
        }

        private static string Line(RankEntry entry)
        {
            var line = $"{entry.Rank}등  {entry.Nickname}  |  {entry.University}  |  지능 {NumberFormat.Short(entry.Intel)}";
            return entry.TalismanLevel >= 7 ? line + $"  |  부적 +{entry.TalismanLevel}" : line;
        }
    }
}
