using System;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 거리는 공식이 아니라 물리 시뮬레이션 결과다. 이 클래스는 업그레이드 레벨을 속력·중력·바람·추진력 같은 물리 값으로 바꿔 준다.
    /// 수치는 모두 기획 데이터에서 읽는다.
    /// </summary>
    public sealed class FlightRules : IStageStats
    {
        private readonly GameState _state;
        private readonly PartService _parts;
        private readonly string _changedId;
        private readonly int _change;

        public FlightRules(GameState state, PartService parts)
            : this(state, parts, null, 0)
        {
        }

        private FlightRules(GameState state, PartService parts, string changedId, int change)
        {
            _state = state;
            _parts = parts;
            _changedId = changedId;
            _change = change;
        }

        /// <summary>id 강화가 levels만큼 더 높다고 친 규칙. 사기 전에 결과가 어떻게 달라지는지 볼 때 쓴다.</summary>
        public FlightRules With(string id, int levels) => new FlightRules(_state, _parts, id, levels);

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

        public PartKind PartKindOf(string partId) => _parts.KindOf(partId);

        public double PartEffect(PartSlot slot) => _parts.EffectAt(slot);

        /// <summary>레벨마다 (1+효과)배가 쌓인 값. 레벨 0이면 1.</summary>
        public double Compound(string id) => Math.Pow(1 + Rule(id), UpgradeLevel(id));

        private double Gain(string id) => Compound(id) - 1;

        private double Rule(string id) => _state.Catalog.EffectOf(id);
    }
}
