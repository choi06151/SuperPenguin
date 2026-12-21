using System;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 거리 = 기본 거리 × Π (1 + 효과)^레벨 × 붙인 거리 파츠 효과, 돈 = 거리 × m당 돈 × 붙인 돈 파츠 효과.
    /// 수치는 모두 기획 데이터에서 읽는다.
    /// 구간은 universities 표(이름, 시작 거리)를 쓴다.
    /// </summary>
    public sealed class FlightRules : IStageStats, IRewardReceiver
    {
        private const string RuleCategory = "rule";
        private readonly GameState _state;

        private readonly BuildService _build;

        public FlightRules(GameState state)
        {
            _state = state;
            _build = new BuildService(state);
        }

        public long FlightDistance
        {
            get
            {
                var distance = Rule("base_distance");
                foreach (var upgrade in _state.Catalog.Upgrades.Where(x => x.Category != RuleCategory))
                {
                    distance *= Math.Pow(1 + upgrade.EffectPerLevel, UpgradeLevel(upgrade.Id));
                }

                distance *= _build.Multiplier(BuildService.DistanceCategory);
                return (long)Math.Round(Math.Min(distance, Player.Limit));
            }
        }

        public int UpgradeLevel(string id) => _state.Player.UpgradeLevel(id);

        public int ZoneIndex(double distance) =>
            Math.Max(0, _state.Catalog.Universities.Count(x => x.MinIntel <= distance) - 1);

        public string ZoneName(double distance) =>
            _state.Catalog.Universities.OrderBy(x => x.MinIntel).ElementAt(ZoneIndex(distance)).Name;

        public FlightResult CompleteFlight(long distance)
        {
            var money = (long)Math.Min(distance * Rule("money_per_meter") * _build.Multiplier(BuildService.MoneyCategory), Player.Limit);
            var best = distance > _state.Player.Intel;
            _state.Player.EarnMoney(money);
            _state.Player.RaiseBest(distance);
            return new FlightResult(distance, money, best, distance >= _state.Catalog.Universities.Max(x => x.MinIntel));
        }

        private double Rule(string id) => _state.Catalog.FindUpgrade(id).EffectPerLevel;
    }
}
