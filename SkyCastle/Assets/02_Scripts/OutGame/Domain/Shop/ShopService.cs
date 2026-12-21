using System;

namespace SkyCastle.Domain
{
    /// <summary>비용 계산과 구매 규칙.</summary>
    public sealed class ShopService
    {
        private readonly GameState _state;

        public ShopService(GameState state) => _state = state;

        public long UpgradeCost(UpgradeDefinition upgrade) =>
            Cost(upgrade.BaseCost, upgrade.CostGrowth, _state.Player.UpgradeLevel(upgrade.Id));

        public long HelperCost(HelperDefinition helper) =>
            Cost(helper.UnlockCost, helper.CostGrowth, _state.Player.HelperLevel(helper.Id));

        public bool IsMaxed(UpgradeDefinition upgrade) => _state.Player.UpgradeLevel(upgrade.Id) >= upgrade.MaxLevel;

        public bool TryBuyUpgrade(string id)
        {
            var upgrade = _state.Catalog.FindUpgrade(id);
            if (IsMaxed(upgrade) || !_state.Player.TrySpend(UpgradeCost(upgrade)))
            {
                return false;
            }

            _state.Player.RaiseUpgrade(id);
            return true;
        }

        public bool TryBuyHelper(string id)
        {
            if (!_state.Player.TrySpend(HelperCost(_state.Catalog.FindHelper(id))))
            {
                return false;
            }

            _state.Player.RaiseHelper(id);
            return true;
        }

        private static long Cost(long baseCost, double growth, int level) =>
            (long)Math.Min(Player.Limit, Math.Round(baseCost * Math.Pow(growth, level)));
    }
}
