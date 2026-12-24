using System;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 비용 = base_cost × cost_growth^레벨. cost_late_from레벨부터는 n레벨 지날 때마다 cost_late_growth^n × (1 + n ÷ cost_knee)^cost_power를 더 곱한다.
    /// 처음에는 싸서 쑥쑥 크고, 나중에는 비용이 버는 돈과 거의 같은 배율로 늘어 성장이 끝나지 않으면서 아주 천천히 느려진다.
    /// 거듭제곱 항은 날개 활공처럼 레벨에 비례해 더해지는 힘이 돈을 앞서 가게 하는 만큼을 되돌린다.
    /// </summary>
    public sealed class ShopService
    {
        private const string LateFromRule = "cost_late_from";
        private const string LateGrowthRule = "cost_late_growth";
        private const string KneeRule = "cost_knee";
        private const string PowerRule = "cost_power";

        private readonly GameState _state;

        public ShopService(GameState state) => _state = state;

        public UpgradeDefinition Find(string id) => _state.Catalog.FindUpgrade(id);

        /// <summary>다음 한 레벨의 비용.</summary>
        public double Cost(string id) => CostAt(id, _state.Player.UpgradeLevel(id));

        /// <summary>다음 levels레벨을 이어서 살 때의 비용.</summary>
        public double Cost(string id, int levels) =>
            Enumerable.Range(_state.Player.UpgradeLevel(id), levels).Sum(x => CostAt(id, x));

        /// <summary>지금 돈으로 이어서 살 수 있는 레벨 수.</summary>
        public int Affordable(string id)
        {
            if (!IsUnlocked(id))
            {
                return 0;
            }

            var level = _state.Player.UpgradeLevel(id);
            var most = Find(id).MaxLevel;
            var money = _state.Player.Money;
            var count = 0;
            for (; level + count < most; count++)
            {
                var cost = CostAt(id, level + count);
                if (cost > money)
                {
                    break;
                }

                money -= cost;
            }

            return count;
        }

        private double CostAt(string id, int level)
        {
            var item = Find(id);
            var cost = item.BaseCost * Math.Pow(item.CostGrowth, level);
            var late = level - Rule(LateFromRule);
            if (Rule(LateGrowthRule) > 0 && late > 0)
            {
                cost *= Math.Pow(Rule(LateGrowthRule), late) * Math.Pow(1 + late / Rule(KneeRule), Rule(PowerRule));
            }

            return Math.Round(Math.Min(cost, Player.Limit));
        }

        private double Rule(string id) => Find(id)?.EffectPerLevel ?? 0;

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

        /// <summary>돈이 되는 데까지 levels레벨을 이어서 산다. 산 레벨 수를 돌려준다.</summary>
        public int Buy(string id, int levels)
        {
            var bought = 0;
            while (bought < levels && TryBuy(id))
            {
                bought++;
            }

            return bought;
        }
    }
}
