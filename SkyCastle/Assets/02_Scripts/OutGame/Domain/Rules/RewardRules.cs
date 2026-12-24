using System;

namespace SkyCastle.Domain
{
    /// <summary>비행 기록으로 돈을 계산해 플레이어에게 주고 최고 기록을 올린다. 수치는 모두 기획 데이터에서 읽는다.</summary>
    public sealed class RewardRules : IRewardReceiver
    {
        private readonly GameState _state;
        private readonly FlightRules _flight;

        public RewardRules(GameState state, FlightRules flight)
        {
            _state = state;
            _flight = flight;
        }

        /// <summary>
        /// 기본 돈 = (거리 + 높이) × m당 돈 + 회전 수 × 바퀴당 돈.
        /// 여기에 묘기(루프마다, 회전 10·100·1000…바퀴를 넘길 때마다)와 기물 착지, 하늘에서 주운 것의 보너스를 비율로 더한다.
        /// 마지막에 복주머니 배율을 곱한다.
        /// 겨루는 기록은 최고 거리 하나다. 최고 높이는 저장만 하고 화면에는 쓰지 않는다.
        /// </summary>
        public FlightResult CompleteFlight(FlightReport report)
        {
            var spin = report.Turns * Rule("money_per_turn");
            var basic = (report.Distance + report.Height) * Rule("money_per_meter") + spin;
            var milestones = report.Turns >= 10 ? Math.Floor(Math.Log10(report.Turns)) : 0;
            var trick = spin + basic * (report.LoopGain + milestones * Rule("spin_bonus"));
            var landing = report.Landmark != null ? basic * Rule("landing_bonus") : 0;
            var sky = basic * report.SkyGain;
            var earned = basic - spin + trick + landing + sky;
            var money = Clamp(earned * _flight.MoneyMultiplier);
            var player = _state.Player;
            var best = report.Distance > player.Intel;
            player.EarnMoney(money);
            player.RaiseBest(report.Distance);
            player.RaiseBestHeight(report.Height);
            return new FlightResult(report, money, Clamp(trick), Clamp(landing), Clamp(sky), Clamp(earned * (_flight.MoneyMultiplier - 1)), best);
        }

        private static double Clamp(double money) => Math.Round(Math.Min(money, Player.Limit));

        private double Rule(string id) => _state.Catalog.EffectOf(id);
    }
}
