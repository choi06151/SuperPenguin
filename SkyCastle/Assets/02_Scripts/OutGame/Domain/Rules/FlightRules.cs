using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 거리는 공식이 아니라 물리 시뮬레이션 결과다. 이 클래스는 업그레이드 레벨을 속력·중력·바람·추진력 같은 물리 값으로 바꿔 주고, 비행이 끝나면 돈을 계산한다.
    /// 수치는 모두 기획 데이터에서 읽는다.
    /// 구간은 universities 표(이름, 시작 거리)를 쓴다.
    /// </summary>
    public sealed class FlightRules : IStageStats, IRewardReceiver
    {
        private readonly GameState _state;

        private readonly BuildService _build;

        public FlightRules(GameState state)
        {
            _state = state;
            _build = new BuildService(state);
        }

        /// <summary>펀치 직후 속력 = 기본 펀치 속력 × 펀치 강화. 강화는 레벨마다 (1+효과)배로 쌓인다.</summary>
        public double PushSpeed => Rule("punch_speed") * Compound("punch");

        public double LaunchMultiplier => Compound("body");

        public double FlapPower(int count) =>
            Rule("flap_power") * Compound("flap") / (1 + Rule("flap_fatigue") * count);

        /// <summary>구름 도약대: 레벨 0은 0, 레벨이 오를수록 기본 값 × ((1+효과)^레벨 − 1).</summary>
        public double LaunchBoost => Rule("cloud_boost") * Gain("cloud_ramp");

        public FlightPhysics Physics => new FlightPhysics(
            1 / Compound("wing"),
            Rule("tailwind_accel") * Gain("tailwind"),
            Rule("jet_accel") * Gain("jet"),
            Rule("jet_seconds"));

        public double LoopLoss => Rule("loop_loss");

        public int UpgradeLevel(string id) => _state.Player.UpgradeLevel(id);

        public PartKind PartKindOf(string partId) => _build.KindOf(partId);

        public double PartEffect(string partId) => Effect(partId);

        private const string SkyPrefix = "sky_";
        private List<SkyObject> _sky;
        private List<long> _skyHeights;

        /// <summary>하늘에서 만나는 것은 upgrades 표의 category가 sky_로 시작하는 행이다. unlock_intel이 나타나기 시작하는 높이(m)이고, 가장 늦게 열린 sky_variety개만 나온다.</summary>
        public IReadOnlyList<SkyObject> SkyObjectsAt(double height)
        {
            if (_sky == null)
            {
                var rows = _state.Catalog.Upgrades.Where(x => x.Category.StartsWith(SkyPrefix)).OrderBy(x => x.UnlockIntel).ToList();
                _sky = rows.Select(x => new SkyObject(x.Id, x.Name, SkyKindOf(x.Category), x.EffectPerLevel)).ToList();
                _skyHeights = rows.Select(x => x.UnlockIntel).ToList();
            }

            var unlocked = _skyHeights.Count(x => x <= height);
            var shown = Math.Min(unlocked, (int)Rule("sky_variety"));
            return _sky.GetRange(unlocked - shown, shown);
        }

        private static SkyKind SkyKindOf(string category)
        {
            switch (category)
            {
                case SkyPrefix + "up":
                    return SkyKind.Up;
                case SkyPrefix + "forward":
                    return SkyKind.Forward;
                case SkyPrefix + "money":
                    return SkyKind.Money;
                default:
                    return SkyKind.Bad;
            }
        }

        private const string HeightAxis = "height";
        private const string DistanceAxis = "distance";

        public int HeightZoneIndex(double height) => ZoneIndex(HeightAxis, height);

        public int DistanceZoneIndex(double distance) => ZoneIndex(DistanceAxis, distance);

        public string HeightZoneName(double height) => ZoneName(HeightAxis, height);

        public string DistanceZoneName(double distance) => ZoneName(DistanceAxis, distance);

        private IEnumerable<UniversityDefinition> Zones(string axis) =>
            _state.Catalog.Universities.Where(x => x.Axis == axis).OrderBy(x => x.MinIntel);

        private int ZoneIndex(string axis, double value) =>
            Math.Max(0, Zones(axis).Count(x => x.MinIntel <= value) - 1);

        private string ZoneName(string axis, double value) => Zones(axis).ElementAtOrDefault(ZoneIndex(axis, value))?.Name ?? "";

        private bool Reached(string axis, long value)
        {
            var last = Zones(axis).LastOrDefault();
            return last != null && value >= last.MinIntel;
        }

        /// <summary>
        /// 기본 돈 = (거리 + 높이) × m당 돈 + 회전 수 × 바퀴당 돈.
        /// 여기에 묘기(루프마다, 회전 10·100·1000…바퀴를 넘길 때마다)와 기물 착지, 하늘에서 주운 것의 보너스를 비율로 더한다.
        /// 높이와 거리는 따로 기록하고, 둘 다 마지막 구간에 처음 닿으면 탈출이다.
        /// </summary>
        public FlightResult CompleteFlight(FlightReport report)
        {
            var spin = report.Turns * Rule("money_per_turn");
            var basic = ((double)report.Distance + report.Height) * Rule("money_per_meter") + spin;
            var milestones = report.Turns >= 10 ? Math.Floor(Math.Log10(report.Turns)) : 0;
            var trick = spin + basic * (report.LoopGain + milestones * Rule("spin_bonus"));
            var landing = report.Landmark != null ? basic * Rule("landing_bonus") : 0;
            var sky = basic * report.SkyGain;
            var money = Clamp(basic - spin + trick + landing + sky);
            var player = _state.Player;
            var bestDistance = report.Distance > player.Intel;
            var bestHeight = report.Height > player.BestHeight;
            var escapedBefore = Reached(DistanceAxis, player.Intel) && Reached(HeightAxis, player.BestHeight);
            player.EarnMoney(money);
            player.RaiseBest(report.Distance);
            player.RaiseBestHeight(report.Height);
            var escaped = !escapedBefore && Reached(DistanceAxis, player.Intel) && Reached(HeightAxis, player.BestHeight);
            return new FlightResult(report, money, Clamp(trick), Clamp(landing), Clamp(sky), bestDistance, bestHeight, escaped);
        }

        private static long Clamp(double money) => (long)Math.Round(Math.Min(money, Player.Limit));

        /// <summary>레벨마다 (1+효과)배가 쌓인 값. 레벨 0이면 1.</summary>
        private double Compound(string id) => Math.Pow(1 + Effect(id), UpgradeLevel(id));

        private double Gain(string id) => Compound(id) - 1;

        private double Effect(string id) => _state.Catalog.FindUpgrade(id)?.EffectPerLevel ?? 0;

        private double Rule(string id) => _state.Catalog.FindUpgrade(id)?.EffectPerLevel ?? 0;
    }
}
