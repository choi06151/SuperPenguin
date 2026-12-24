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

        private readonly string _changedId;
        private readonly int _change;

        public FlightRules(GameState state)
            : this(state, null, 0)
        {
        }

        private FlightRules(GameState state, string changedId, int change)
        {
            _state = state;
            _build = new BuildService(state);
            _changedId = changedId;
            _change = change;
        }

        /// <summary>id 강화가 levels만큼 더 높다고 친 규칙. 사기 전에 결과가 어떻게 달라지는지 볼 때 쓴다.</summary>
        public FlightRules With(string id, int levels) => new FlightRules(_state, id, levels);

        /// <summary>펀치 직후 속력 = 기본 펀치 속력 × 펀치 강화. 강화는 레벨마다 (1+효과)배로 쌓인다.</summary>
        public double PushSpeed => Rule("punch_speed") * Compound("punch");

        public double LaunchMultiplier => Compound("body");

        public double FlapPower(int count) =>
            Rule("flap_power") * Compound("flap") / (1 + Rule("flap_fatigue") * count);

        /// <summary>높은 곳에서 내려올수록 빨라진다. 강화는 레벨마다 (1+효과)배로 쌓인다.</summary>
        public double SlidePull => Compound("length");

        /// <summary>
        /// 날개는 공중 중력을 Compound로 나누고, 떨어질 때는 레벨 × wing_glide만큼 더 덜어 활공한다.
        /// 순풍과 제트 팩의 힘은 발사 속력에 비례하고 wind_power, jet_power × (Compound − 1)이다. 그래서 펀치·밥·슬라이드를 키우면 같이 커진다.
        /// 제트 팩의 분사 횟수는 jet_levels레벨마다 하나씩 늘고 jet_max에서 멈춘다. 그 뒤로는 한 번의 힘만 세진다.
        /// </summary>
        public FlightPhysics Physics => new FlightPhysics(
            1 / Compound("wing"),
            1 + Rule("wing_glide") * UpgradeLevel("wing"),
            Rule("wind_power") * Gain("tailwind"),
            Rule("jet_power") * Gain("jet"),
            JetCount);

        /// <summary>제트 팩이 한 비행에서 불을 뿜는 횟수.</summary>
        public int JetCount
        {
            get
            {
                var levels = (int)Rule("jet_levels");
                var most = (int)Rule("jet_max");
                var count = 1 + (levels > 0 ? UpgradeLevel("jet") / levels : 0);
                return most > 0 ? Math.Min(most, count) : count;
            }
        }

        /// <summary>버는 돈에 곱하는 값. 복주머니 강화가 키운다.</summary>
        public double MoneyMultiplier => Compound("gold");

        /// <summary>
        /// 점프대의 가속은 실제 중력이 아니라 모양에 대한 기대를 따른다. 내려온 높이마다 지금 속력에 비례해 빨라져서 후반에도 똑같이 도움이 되고,
        /// 가파르게, 한 번에 길게 떨어질수록 더 빨라진다. 한 번에 떨어진 높이의 덤은 drop_depth_max유닛까지만 커진다(끝없이 높은 절벽 하나로 모든 것을 건너뛰지 않게). 올라가면 느려지고 길이 길수록 물살이 약해지므로, 떨어지지 않는 점프대는 손해다.
        /// </summary>
        public double RampGain(double drop, double length, double fallen)
        {
            if (length <= 0)
            {
                return 1;
            }

            var change = drop <= 0 ? Rule("climb_loss") : Rule("drop_power") * (drop / length) * (1 + Rule("drop_depth") * Math.Min(fallen, Rule("drop_depth_max")));
            return Math.Exp(change * drop - Rule("ramp_drag") * length);
        }

        public double LoopLoss => Rule("loop_loss");

        public int UpgradeLevel(string id) => _state.Player.UpgradeLevel(id) + (id == _changedId ? _change : 0);

        public PartKind PartKindOf(string partId) => _build.KindOf(partId);

        public double PartEffect(PartSlot slot) => _build.EffectAt(slot);

        private const string SkyPrefix = "sky_";
        private List<SkyObject> _sky;
        private List<double> _skyHeights;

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

        private const string LoopRule = "world_loop";
        private ZoneLadder _heights;
        private ZoneLadder _distances;
        private ZoneLadder _titles;

        /// <summary>높이 구간. 끝없이 이어진다.</summary>
        public ZoneLadder Heights => _heights ??= Ladder("height", (int)Rule(LoopRule));

        /// <summary>거리 구간. 끝없이 이어진다.</summary>
        public ZoneLadder Distances => _distances ??= Ladder("distance", (int)Rule(LoopRule));

        private ZoneLadder Titles => _titles ??= Ladder("title", 0);

        public int HeightZoneIndex(double height) => Heights.IndexOf(height);

        public int DistanceZoneIndex(double distance) => Distances.IndexOf(distance);

        public int HeightZoneArt(int zone) => Heights.ArtOf(zone);

        public int DistanceZoneArt(int zone) => Distances.ArtOf(zone);

        /// <summary>최고 거리로 받는 칭호(일반 펭귄, 날렵 펭귄…).</summary>
        public string TitleOf(double distance) => Titles.NameOf(Titles.IndexOf(distance));

        private ZoneLadder Ladder(string axis, int loop) =>
            new ZoneLadder(_state.Catalog.Universities.Where(x => x.Axis == axis), loop);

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
            var money = Clamp(earned * MoneyMultiplier);
            var player = _state.Player;
            var best = report.Distance > player.Intel;
            player.EarnMoney(money);
            player.RaiseBest(report.Distance);
            player.RaiseBestHeight(report.Height);
            return new FlightResult(report, money, Clamp(trick), Clamp(landing), Clamp(sky), Clamp(earned * (MoneyMultiplier - 1)), best);
        }

        private static double Clamp(double money) => Math.Round(Math.Min(money, Player.Limit));

        /// <summary>레벨마다 (1+효과)배가 쌓인 값. 레벨 0이면 1.</summary>
        public double Compound(string id) => Math.Pow(1 + Effect(id), UpgradeLevel(id));

        private double Gain(string id) => Compound(id) - 1;

        private double Effect(string id) => _state.Catalog.FindUpgrade(id)?.EffectPerLevel ?? 0;

        private double Rule(string id) => _state.Catalog.FindUpgrade(id)?.EffectPerLevel ?? 0;
    }
}
