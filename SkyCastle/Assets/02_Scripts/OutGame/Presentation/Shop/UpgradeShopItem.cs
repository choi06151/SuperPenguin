using System;
using SkyCastle.Domain;
using SkyCastle.Shared;

namespace SkyCastle.Presentation
{
    public sealed class UpgradeShopItem : IShopItem
    {
        private readonly GameState _state;
        private readonly ShopService _shop;
        private readonly string _id;
        private readonly Func<string> _describe;

        public UpgradeShopItem(GameState state, ShopService shop, string id, Func<string> describe)
        {
            _state = state;
            _shop = shop;
            _id = id;
            _describe = describe;
        }

        public ShopCardModel Read()
        {
            var upgrade = _state.Catalog.FindUpgrade(_id);
            var maxed = _shop.IsMaxed(upgrade);
            var cost = _shop.UpgradeCost(upgrade);
            var price = maxed ? "최대" : NumberFormat.Short(cost) + "원";
            return new ShopCardModel($"{upgrade.Name} Lv.{_state.Player.UpgradeLevel(_id)}",
                _describe() + "\n" + price, !maxed && _state.Player.Money >= cost);
        }

        public bool TryBuy() => _shop.TryBuyUpgrade(_id);
    }
}
