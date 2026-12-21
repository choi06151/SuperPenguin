using SkyCastle.Domain;

namespace SkyCastle.Presentation
{
    /// <summary>카드 id에 해당하는 상품을 만든다.</summary>
    public sealed class ShopItemFactory
    {
        private readonly GameState _state;
        private readonly ShopService _shop;
        private readonly GameRules _rules;

        public ShopItemFactory(GameState state, ShopService shop, GameRules rules)
        {
            _state = state;
            _shop = shop;
            _rules = rules;
        }

        public IShopItem Upgrade(string id) => new UpgradeShopItem(_state, _shop, id, () => Describe(id));

        public IShopItem Helper(string id) => new HelperShopItem(_state, _shop, id, DescribeHelper(id));

        private string Describe(string id)
        {
            switch (id)
            {
                case UpgradeIds.Power:
                    return $"한 번에 {_rules.DropsPerPunch}개 (10 글러브, 25 기계)";
                case UpgradeIds.Speed:
                    return $"주먹 쿨타임 {_rules.PunchCooldown:0.00}초";
                case UpgradeIds.Variety:
                    return "새 낙하물 해금";
                case UpgradeIds.Luck:
                    return "희귀 낙하물 확률 증가";
                case UpgradeIds.Head:
                    return $"머리 명중률 {_rules.HeadHitRate:P0}";
                case UpgradeIds.Memory:
                    return $"지능 획득 x{_rules.IntelBonus:0.0}";
                default:
                    return string.Empty;
            }
        }

        private static string DescribeHelper(string id)
        {
            switch (id)
            {
                case HelperIds.Squirrel:
                    return "나무에서 자동으로 떨굼";
                case HelperIds.Monk:
                    return "죽비로 머리를 쳐서 지능";
                case HelperIds.Mom:
                    return "가끔 등짝 스매싱, 획득량 증가";
                default:
                    return string.Empty;
            }
        }
    }
}
