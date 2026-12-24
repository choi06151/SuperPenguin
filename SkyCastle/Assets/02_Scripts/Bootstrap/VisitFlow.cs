using SkyCastle.Domain;
using SkyCastle.InGame;
using SkyCastle.Presentation;

namespace SkyCastle.Bootstrap
{
    /// <summary>다른 펭귄에게 놀러 가면 무대를 그 펭귄의 것으로 바꾸고, 돌아오면 내 것으로 되돌린다.</summary>
    internal sealed class VisitFlow
    {
        private readonly FlightDirector _director;
        private readonly BuildBoard _board;
        private readonly SuperLook _superLook;
        private readonly GameFlow _game;
        private readonly RankingPresenter _ranking;
        private readonly StageRules _home;

        public VisitFlow(FlightDirector director, BuildBoard board, SuperLook superLook, GameFlow game, RankingPresenter ranking,
            VisitPresenter visit, StageRules home)
        {
            _director = director;
            _board = board;
            _superLook = superLook;
            _game = game;
            _ranking = ranking;
            _home = home;
            visit.Arrived += Arrive;
            visit.Left += Leave;
        }

        private void Arrive(GameState visited, bool isFirst)
        {
            _game.LeaveHome();
            var rules = new StageRules(visited);
            _director.Visit(rules.Flight, rules.Ramp);
            _board.Draw(rules.Parts.Layout);
            _superLook.Show(isFirst);
        }

        private void Leave()
        {
            _director.Return(_home.Flight, _home.Ramp);
            _board.Draw(_home.Parts.Layout);
            _superLook.Show(_ranking.IsMeFirst);
            _game.ComeHome();
        }
    }
}
