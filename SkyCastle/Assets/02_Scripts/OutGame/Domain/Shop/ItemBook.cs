using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>기획 데이터에서 상품·파츠·조각의 수치와 해금을 찾는 책. 사고파는 규칙들이 함께 쓴다.</summary>
    public sealed class ItemBook
    {
        private readonly GameState _state;

        public ItemBook(GameState state) => _state = state;

        /// <summary>없으면 null.</summary>
        public UpgradeDefinition Find(string id) => _state.Catalog.FindUpgrade(id);

        /// <summary>레벨마다의 효과이거나, 규칙 행의 값. 없으면 0.</summary>
        public double Effect(string id) => _state.Catalog.EffectOf(id);

        /// <summary>최고 거리가 해금 거리에 닿았는가.</summary>
        public bool IsUnlocked(string id) => _state.Player.Intel >= Find(id).UnlockIntel;

        /// <summary>category가 prefix로 시작하는 것들.</summary>
        public IEnumerable<UpgradeDefinition> InCategory(string prefix) =>
            _state.Catalog.Upgrades.Where(x => x.Category.StartsWith(prefix));

        /// <summary>최고 거리가 from에서 to로 늘면서 새로 열린 상품·파츠·조각. 값이 있는 행만 본다(하늘에서 만나는 것 등은 뺀다).</summary>
        public IEnumerable<UpgradeDefinition> UnlockedBetween(double from, double to) =>
            _state.Catalog.Upgrades.Where(x => x.BaseCost > 0 && x.UnlockIntel > from && x.UnlockIntel <= to);

        /// <summary>count개를 이미 산 뒤의 값: base_cost × cost_growth^count. 반올림하기 전이다.</summary>
        public double Price(string id, int count) => Find(id).BaseCost * Math.Pow(Find(id).CostGrowth, count);

        /// <summary>실제로 주고받는 돈.</summary>
        public static double Round(double cost) => Math.Round(Math.Min(cost, Player.Limit));
    }
}
