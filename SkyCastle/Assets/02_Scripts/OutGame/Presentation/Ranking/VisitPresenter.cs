using System;
using System.Linq;
using SkyCastle.Domain;
using SkyCastle.UseCases;

namespace SkyCastle.Presentation
{
    /// <summary>순위표에서 고른 펭귄에게 놀러 간다. 구경만 하므로 내 상태는 바뀌지 않는다.</summary>
    public sealed class VisitPresenter
    {
        private const string UpgradeCategory = "upgrade";
        private const string Travelling = "놀러 가는 중...";

        private readonly IVisitView _view;
        private readonly IGameView _game;
        private readonly ISoundPlayer _sounds;
        private readonly RankingPresenter _ranking;
        private readonly GameState _state;
        private readonly RankingService _service;
        private RankEntry _visited; // 지금 보고 있는 펭귄. 내 무대에 있으면 null
        private bool _loading;

        public VisitPresenter(IVisitView view, IGameView game, ISoundPlayer sounds, RankingPresenter ranking, GameState state,
            RankingService service)
        {
            _view = view;
            _game = game;
            _sounds = sounds;
            _ranking = ranking;
            _state = state;
            _service = service;
            _ranking.Picked += Visit;
            _view.StepRequested += Step;
            _view.BackRequested += Leave;
        }

        /// <summary>그 펭귄의 무대에 도착했다. 뒤 값은 그 펭귄이 1등(슈퍼 펭귄)인가.</summary>
        public event Action<GameState, bool> Arrived;
        /// <summary>내 무대로 돌아왔다.</summary>
        public event Action Left;

        private async void Visit(RankEntry entry)
        {
            if (_loading)
            {
                return;
            }

            _loading = true;
            var from = _visited;
            _sounds.Play(SoundId.Tap);
            ShowStatus(Travelling);
            try
            {
                var profile = await _service.LoadProfileAsync(entry.Nickname);
                if (_visited != from || (from == null && !_ranking.IsOpen))
                {
                    return; // 기다리는 동안 순위표를 닫았거나 돌아갔다
                }

                Arrive(entry, profile);
            }
            catch (ServiceException)
            {
                _sounds.Play(SoundId.Deny);
                ShowStatus("놀러 가지 못했어요. 다시 눌러 주세요");
            }
            finally
            {
                _loading = false;
            }
        }

        private void ShowStatus(string text)
        {
            if (_visited == null)
            {
                _ranking.ShowHint(text);
            }
            else
            {
                _view.ShowRecord(text);
            }
        }

        private void Arrive(RankEntry entry, PenguinProfile profile)
        {
            _visited = entry;
            var visited = profile.ToState(_state.Catalog);
            _view.Show(profile.Nickname, $"{entry.Rank}위  {_ranking.TitleOf(entry)}  {NumberFormat.Distance(profile.Distance)}");
            _view.ShowSteps(_ranking.Neighbour(entry, -1) != null, _ranking.Neighbour(entry, 1) != null);
            ShowGear(visited);
            Arrived?.Invoke(visited, entry.Rank == 1);
            _game.SetVisiting(true); // 무대가 바뀐 뒤에 화면을 켠다
            _sounds.Play(SoundId.Place);
        }

        private void ShowGear(GameState visited)
        {
            var upgrades = visited.Catalog.Upgrades.Where(x => x.Category == UpgradeCategory).ToList();
            for (var i = 0; i < _view.GearCount; i++)
            {
                var level = i < upgrades.Count ? visited.Player.UpgradeLevel(upgrades[i].Id) : 0;
                _view.ShowGear(i, i < upgrades.Count ? $"{upgrades[i].Name}\n<size=44>Lv.{level}</size>" : "", level > 0);
            }

            _view.ShowTrack($"점프대 {visited.Player.Ramp.Pieces.Count}칸    파츠 {visited.Player.Layout.Parts.Count}개");
        }

        private void Step(int direction)
        {
            var next = _ranking.Neighbour(_visited, direction);
            if (next != null)
            {
                Visit(next);
            }
        }

        private void Leave()
        {
            _visited = null;
            _sounds.Play(SoundId.Tap);
            _view.Hide();
            _game.SetVisiting(false);
            Left?.Invoke();
        }
    }
}
