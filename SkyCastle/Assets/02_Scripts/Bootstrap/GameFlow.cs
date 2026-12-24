using System.Collections.Generic;
using SkyCastle.Domain;
using SkyCastle.InGame;
using SkyCastle.Presentation;

namespace SkyCastle.Bootstrap
{
    /// <summary>한 판의 흐름: 상점을 닫고 발사 → 착지 결과 → 출발대로 돌아와 상점을 다시 연다. 무대와 화면이 서로 모르므로 여기서 잇는다.</summary>
    internal sealed class GameFlow
    {
        private readonly FlightDirector _director;
        private readonly StageEffects _effects;
        private readonly IGameView _view;
        private readonly ShopPresenter _shop;
        private readonly FlightPresenter _flight;
        private readonly ResultPresenter _result;
        private readonly RankingPresenter _ranking;
        private readonly IReadOnlyList<IHomeMenu> _menus;

        public GameFlow(FlightDirector director, StageEffects effects, IGameView view, ShopPresenter shop, FlightPresenter flight,
            ResultPresenter result, RankingPresenter ranking, IReadOnlyList<IHomeMenu> menus)
        {
            _director = director;
            _effects = effects;
            _view = view;
            _shop = shop;
            _flight = flight;
            _result = result;
            _ranking = ranking;
            _menus = menus;
            _view.LaunchRequested += Launch;
            _director.Finished += Finish;
        }

        /// <summary>홈 화면을 떠난다(발사하거나 놀러 간다).</summary>
        public void LeaveHome()
        {
            _shop.Close();
            SetAway(true);
        }

        /// <summary>홈 화면으로 돌아온다.</summary>
        public void ComeHome()
        {
            _view.SetFlying(false);
            _shop.Open();
            _result.AnnounceTitle();
            SetAway(false);
        }

        private async void Launch()
        {
            _flight.Begin();
            _shop.MarkSeen();
            _view.SetFlying(true);
            LeaveHome();
            await _director.LaunchAsync();
        }

        private async void Finish(FlightResult result)
        {
            if (result.IsBest)
            {
                _effects.Celebrate();
            }

            await _result.ShowAsync(result);
            _director.ResetStage(); // 펭귄을 출발대로 되돌리고 다음 발사를 기다린다
            if (result.IsBest)
            {
                _director.Cheer();
            }

            ComeHome();
            if (result.IsBest)
            {
                await _ranking.RefreshAsync();
            }
        }

        private void SetAway(bool isAway)
        {
            foreach (var menu in _menus)
            {
                menu.SetAway(isAway);
            }
        }
    }
}
