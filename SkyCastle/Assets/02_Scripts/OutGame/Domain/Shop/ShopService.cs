using System;

namespace SkyCastle.Domain
{
    /// <summary>비용 = base_cost × cost_growth^현재레벨.</summary>
    public sealed class ShopService
    {
        private readonly GameState _state;

        public ShopService(GameState state) => _state = state;

        public UpgradeDefinition Find(string id) => _state.Catalog.FindUpgrade(id);

        public long Cost(string id)
        {
            var item = Find(id);
            var cost = item.BaseCost * Math.Pow(item.CostGrowth, _state.Player.UpgradeLevel(id));
            return (long)Math.Round(Math.Min(cost, Player.Limit));
        }

        /// <summary>최고 거리가 해금 거리에 닿았는가.</summary>
        public bool IsUnlocked(string id) => _state.Player.Intel >= Find(id).UnlockIntel;

        public bool IsMax(string id) => _state.Player.UpgradeLevel(id) >= Find(id).MaxLevel;

        public bool CanBuy(string id) => IsUnlocked(id) && !IsMax(id) && _state.Player.Money >= Cost(id);

        public bool TryBuy(string id)
        {
            if (!IsUnlocked(id) || IsMax(id) || !_state.Player.TrySpend(Cost(id)))
            {
                return false;
            }

            _state.Player.RaiseUpgrade(id);
            return true;
        }
    }
}
