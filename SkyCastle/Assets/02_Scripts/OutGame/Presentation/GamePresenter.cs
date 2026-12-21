using SkyCastle.Domain;
using SkyCastle.UseCases;

namespace SkyCastle.Presentation
{
    /// <summary>화면과 게임 상태를 잇는다.</summary>
    public sealed class GamePresenter
    {
        private readonly GameView _view;
        private readonly GameState _state;
        private readonly FlightRules _rules;
        private readonly ShopService _shop;
        private readonly ProgressService _progress;

        public GamePresenter(GameView view, GameState state, FlightRules rules, ShopService shop, ProgressService progress)
        {
            _view = view;
            _state = state;
            _rules = rules;
            _shop = shop;
            _progress = progress;
            _progress.Failed += error => _view.ShowMessage($"저장 실패: {error.Message}");
            _progress.Restored += Refresh;
        }

        public void Buy(string id)
        {
            if (!_shop.TryBuy(id))
            {
                return;
            }

            Refresh();
            Save();
        }

        public void ShowFlying() => _view.SetFlying(true);

        public void ShowDistance(double distance) =>
            _view.ShowDistance(NumberFormat.Distance(distance), _rules.ZoneName(distance));

        public void ShowResult(FlightResult result)
        {
            var record = result.IsBest ? "  신기록!" : "";
            _view.SetFlying(false);
            _view.ShowMessage($"{NumberFormat.Distance(result.Distance)} 날았다{record}\n+{NumberFormat.Short(result.Money)}원");
            if (result.Escaped && result.IsBest)
            {
                _view.ShowEnding();
            }

            Refresh();
            Save();
        }

        public void Refresh()
        {
            _view.ShowWallet($"{NumberFormat.Short(_state.Player.Money)}원",
                $"최고 {NumberFormat.Distance(_state.Player.Intel)}");
            foreach (var card in _view.Cards)
            {
                var item = _shop.Find(card.ItemId);
                var cost = _shop.IsMax(card.ItemId) ? "MAX" : $"{NumberFormat.Short(_shop.Cost(card.ItemId))}원";
                card.Show($"{item.Name} Lv.{_state.Player.UpgradeLevel(card.ItemId)}", cost, _shop.CanBuy(card.ItemId));
            }
        }

        private async void Save() => await _progress.SaveAsync();
    }
}
