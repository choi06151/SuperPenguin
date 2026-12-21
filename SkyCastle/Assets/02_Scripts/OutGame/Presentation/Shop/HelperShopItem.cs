using SkyCastle.Domain;
using SkyCastle.Shared;

namespace SkyCastle.Presentation
{
    public sealed class HelperShopItem : IShopItem
    {
        private readonly GameState _state;
        private readonly ShopService _shop;
        private readonly string _id;
        private readonly string _description;

        public HelperShopItem(GameState state, ShopService shop, string id, string description)
        {
            _state = state;
            _shop = shop;
            _id = id;
            _description = description;
        }

        public ShopCardModel Read()
        {
            var helper = _state.Catalog.FindHelper(_id);
            var level = _state.Player.HelperLevel(_id);
            var cost = _shop.HelperCost(helper);
            var title = level == 0 ? helper.Name + " (미해금)" : $"{helper.Name} Lv.{level}";
            return new ShopCardModel(title, _description + "\n" + NumberFormat.Short(cost) + "원",
                _state.Player.Money >= cost);
        }

        public bool TryBuy() => _shop.TryBuyHelper(_id);
    }
}
