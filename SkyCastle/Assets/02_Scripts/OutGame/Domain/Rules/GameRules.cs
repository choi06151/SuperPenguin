using System;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>강화 효과, 확률, 획득량 계산.</summary>
    public sealed class GameRules : IStageStats, IRewardReceiver
    {
        private readonly GameState _state;
        private readonly Random _random;
        private double _buff = 1;

        public GameRules(GameState state, Random random)
        {
            _state = state;
            _random = random;
        }

        public int DropsPerPunch => 1 + (int)Effect(UpgradeIds.Power);
        public float PunchCooldown => (float)Math.Max(0.1, 0.45 * (1 - Effect(UpgradeIds.Speed)));
        public double HeadHitRate => Math.Min(0.9, 0.25 + Effect(UpgradeIds.Head));
        public float HeadScale => 1 + (_state.Player.UpgradeLevel(UpgradeIds.Head) * 0.035f);
        public double IntelBonus => 1 + Effect(UpgradeIds.Memory);
        public int PowerLevel => _state.Player.UpgradeLevel(UpgradeIds.Power);
        public int VarietyLevel => _state.Player.UpgradeLevel(UpgradeIds.Variety);
        public double TalismanMultiplier => _state.Catalog.FindTalisman(_state.Player.TalismanLevel)?.Multiplier ?? 1;

        // 누적 MaxLevel 레벨마다 획득량이 EffectPerLevel배가 된다.
        private double MilestoneMultiplier
        {
            get
            {
                var rule = _state.Catalog.FindUpgrade(UpgradeIds.Milestone);
                return rule == null ? 1 : Math.Pow(rule.EffectPerLevel, _state.Player.TotalLevels / rule.MaxLevel);
            }
        }

        public int HelperLevel(string id) => _state.Player.HelperLevel(id);

        public HelperDefinition FindHelper(string id) => _state.Catalog.FindHelper(id);

        public bool RollHeadHit() => _random.NextDouble() < HeadHitRate;

        public DropDefinition RollDrop()
        {
            var luck = 1 + Effect(UpgradeIds.Luck);
            var pool = _state.Catalog.DropItems.Where(x => x.UnlockLevel <= VarietyLevel).ToList();
            var roll = _random.NextDouble() * pool.Sum(x => Weight(x, luck));
            foreach (var drop in pool)
            {
                roll -= Weight(drop, luck);
                if (roll <= 0)
                {
                    return drop;
                }
            }

            return pool[0];
        }

        public long EarnIntel(double baseAmount)
        {
            var amount = Round(baseAmount * IntelBonus * TalismanMultiplier * MilestoneMultiplier * _buff);
            _state.Player.EarnIntel(amount);
            return amount;
        }

        public long EarnMoney(double baseAmount)
        {
            var amount = Round(baseAmount * TalismanMultiplier * MilestoneMultiplier * _buff);
            _state.Player.EarnMoney(amount);
            return amount;
        }

        public void SetBuff(double multiplier) => _buff = multiplier;

        private static long Round(double value) => (long)Math.Clamp(Math.Round(value), 1, Player.Limit);

        private static double Weight(DropDefinition drop, double luck) =>
            drop.UnlockLevel == 0 ? drop.Weight : drop.Weight * luck;

        private double Effect(string id)
        {
            var upgrade = _state.Catalog.FindUpgrade(id);
            return upgrade == null ? 0 : _state.Player.UpgradeLevel(id) * upgrade.EffectPerLevel;
        }
    }
}
