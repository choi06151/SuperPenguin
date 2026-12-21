using SkyCastle.Domain;
using SkyCastle.Shared;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>게임 화면의 흐름: 자동 저장, 모의고사, 부적, 수능 전환.</summary>
    public sealed class GamePresenter : MonoBehaviour
    {
        private const float SaveInterval = 15;
        private const float CatalogInterval = 60;
        private const string InSeoulId = "inseoul";

        [SerializeField] private TopBarView _topBar;
        [SerializeField] private ShopView _shop;
        [SerializeField] private ResultPopup _result;
        [SerializeField] private MockExamPopup _mockExam;
        [SerializeField] private RankingPopup _ranking;
        [SerializeField] private ReportPopup _report;
        [SerializeField] private Sprite _momHappy;
        [SerializeField] private Sprite _momAngry;

        private GameState _state;
        private ProgressService _progress;
        private ExamService _exam;
        private ISoundPlayer _sound;
        private IMomVoice _mom;
        private float _saveTimer;
        private float _catalogTimer;
        private bool _reportShown;

        public void Initialize(GameState state, GameRules rules, ProgressService progress, ExamService exam,
            ISoundPlayer sound, IMomVoice mom)
        {
            _state = state;
            _progress = progress;
            _exam = exam;
            _sound = sound;
            _mom = mom;
            progress.Failed += OnFailed;
            progress.Restored += OnRestored;

            var factory = new ShopItemFactory(state, new ShopService(state), rules);
            _ranking.Initialize(progress, exam);
            _report.Initialize(_ranking.Show);
            _topBar.Initialize(state, exam, RunMockExam, _ranking.Show);
            _shop.Initialize(factory, state, () => _sound.Play(SoundId.Buy), EnhanceTalismanAsync);
        }

        private void Update()
        {
            if (_state == null)
            {
                return;
            }

            _saveTimer += Time.unscaledDeltaTime;
            if (_saveTimer >= SaveInterval)
            {
                _saveTimer = 0;
                Save();
            }

            _catalogTimer += Time.unscaledDeltaTime;
            if (_catalogTimer >= CatalogInterval)
            {
                _catalogTimer = 0;
                RefreshCatalog();
            }

            // 수능 시각이 뒤로 미뤄지면 다시 열린다
            if (!_exam.IsOver)
            {
                _reportShown = false;
            }
            else if (!_reportShown)
            {
                _reportShown = true;
                ShowReport();
            }
        }

        private async void Save() => await _progress.SaveAsync();

        private async void RefreshCatalog()
        {
            try
            {
                await _exam.RefreshAsync();
            }
            catch (ServiceException exception)
            {
                Debug.LogWarning(exception.Message);
            }
        }

        private async void RunMockExam()
        {
            await _mockExam.PlayAsync();
            Save();

            var intel = _state.Player.Intel;
            var good = intel >= _state.Catalog.Universities.Find(x => x.Id == InSeoulId).MinIntel;
            _sound.Play(good ? SoundId.Success : SoundId.Buy);
            _result.Show($"예상: {_state.Catalog.UniversityFor(intel).Name}",
                good ? "\"우리 애가 해낼 줄 알았어!\"" : "\"이 성적으로 어딜 가니?\"",
                good ? _momHappy : _momAngry);
        }

        private async Awaitable EnhanceTalismanAsync()
        {
            var result = await _progress.EnhanceTalismanAsync();
            if (result == null)
            {
                return;
            }

            _sound.Play(result.Success ? SoundId.Success : SoundId.Fail);
            var level = _state.Player.TalismanLevel;
            if (!result.Success)
            {
                _result.Show("부적이 찢어졌다...", "\"그게 얼마짜린데!!\"", _momAngry);
            }
            else if (level == 0)
            {
                _result.Show("부적 장만!", "이제 강화해 보자", _momHappy);
            }
            else
            {
                var multiplier = _state.Catalog.FindTalisman(level).Multiplier;
                _result.Show("강화 성공!", $"+{level}  획득 배수 x{multiplier:0.0}", _momHappy);
            }
        }

        private async void ShowReport()
        {
            RankEntry record = null;
            try
            {
                record = (await _progress.LoadLeaderboardAsync()).Me;
            }
            catch (ServiceException exception)
            {
                Debug.LogWarning(exception.Message);
            }

            _report.Show(record, _state.Catalog.UniversityFor(_state.Player.Intel).Name);
            _sound.Play(SoundId.Success);
        }

        private void OnFailed(ServiceException exception)
        {
            Debug.LogWarning($"{exception.Code}: {exception.Message}");
            if (exception.Code == "UNAUTHORIZED")
            {
                _mom.Say("로그인이 끊겼어.\n새로고침 해!", MomFace.Angry, 10);
            }
            else
            {
                _mom.Say(exception.Message, MomFace.Angry);
            }
        }

        private void OnRestored() => _mom.Say("서버 기록으로\n맞췄어");
    }
}
