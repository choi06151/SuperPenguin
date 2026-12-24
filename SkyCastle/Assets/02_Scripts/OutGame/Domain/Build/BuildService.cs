using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 파츠를 붙이고 합치고 떼는 규칙과 점프대 조각을 잇는 규칙. 붙일 때 바로 돈이 나가고, 떼기는 무료다.
    /// 파츠는 upgrades 표의 category가 part_로, 조각은 shape_로 시작하는 행이다. 수치는 모두 기획 데이터에서 읽는다.
    /// </summary>
    public sealed class BuildService : IRampShape
    {
        private const string PartPrefix = "part_";
        private const string PiecePrefix = "shape_";
        private const string RefundRule = "refund_ratio";
        private const string MergeRule = "merge_bonus";
        private const string LoopRule = "loop_bonus";
        private const string GapRule = "gap_bonus";
        private const string HumpRule = "hump_bonus";
        private const string BigLoopRule = "bigloop_bonus";
        private const string TwistRule = "twist_bonus";
        private const string CliffRule = "cliff_length";
        private const string LatePieceRule = "ramp_late_from";
        private const string LatePieceGrowthRule = "ramp_late_growth";
        private const double LoopAngle = 360;

        private readonly GameState _state;

        public BuildService(GameState state) => _state = state;

        public UpgradeDefinition Find(string id) => _state.Catalog.FindUpgrade(id);

        /// <summary>최고 거리가 해금 거리에 닿았는가.</summary>
        public bool IsUnlocked(string id) => _state.Player.Intel >= Find(id).UnlockIntel;

        private double Effect(string id) => Find(id)?.EffectPerLevel ?? 0;

        private static double Round(double cost) => Math.Round(Math.Min(cost, Player.Limit));

        /// <summary>count개를 이미 산 뒤의 값: base_cost × cost_growth^count.</summary>
        private double Price(string id, int count) => Find(id).BaseCost * Math.Pow(Find(id).CostGrowth, count);

        // ---- 파츠: 슬라이드와 점프대의 자리에 붙인다 ----

        public IEnumerable<UpgradeDefinition> Parts => _state.Catalog.Upgrades.Where(x => x.Category.StartsWith(PartPrefix));

        public SlideLayout Layout => _state.Player.Layout;

        /// <summary>같은 파츠를 많이 살수록 비싸진다. 새 자리에 붙이든 합치든 같은 값이다.</summary>
        public double PlaceCost(string id) => Round(Price(id, Layout.Count(id)));

        public bool CanAffordPart(string id) => _state.Player.Money >= PlaceCost(id);

        /// <summary>떼면 돌려받는 돈. 그 파츠에 쓴 돈 × refund_ratio.</summary>
        public double PartRefund(PartSlot slot)
        {
            var id = Layout.IdAt(slot);
            if (id == null || Find(id) == null)
            {
                return 0;
            }

            var paid = 0.0;
            var count = Layout.Count(id);
            for (var i = 1; i <= Layout.LevelAt(slot); i++)
            {
                paid += Price(id, count - i);
            }

            return Round(paid * Effect(RefundRule));
        }

        /// <summary>그 자리에 같은 파츠가 있어서 붙이면 합쳐지는가.</summary>
        public bool CanMerge(string id, PartSlot slot) =>
            Find(id) != null && Layout.IdAt(slot) == id && Layout.LevelAt(slot) < Find(id).MaxLevel;

        public bool CanPlace(string id, PartSlot slot) =>
            Find(id) != null && IsUnlocked(id) && Exists(slot) && (!Layout.Has(slot) || CanMerge(id, slot))
            && CanAffordPart(id);

        /// <summary>점프대 자리는 그 조각이 있어야 있다.</summary>
        private bool Exists(PartSlot slot) => !slot.OnRamp || slot.Index < Ramp.Pieces.Count;

        /// <summary>빈 자리에 붙이거나, 같은 파츠와 합쳐 레벨을 올린다.</summary>
        public bool TryPlace(string id, PartSlot slot)
        {
            if (!CanPlace(id, slot) || !_state.Player.TrySpend(PlaceCost(id)))
            {
                return false;
            }

            Layout.Place(slot, id);
            return true;
        }

        public bool TryRemove(PartSlot slot)
        {
            if (!Layout.Has(slot))
            {
                return false;
            }

            _state.Player.EarnMoney(PartRefund(slot));
            Layout.Remove(slot);
            return true;
        }

        public PartKind KindOf(string id)
        {
            switch (Find(id)?.Category)
            {
                case PartPrefix + "distance":
                    return PartKind.Speed;
                case PartPrefix + "spring":
                    return PartKind.Spring;
                case PartPrefix + "spin":
                    return PartKind.Spin;
                case PartPrefix + "magnet":
                    return PartKind.Magnet;
                case PartPrefix + "balloon":
                    return PartKind.Balloon;
                case PartPrefix + "booster":
                    return PartKind.Booster;
                case PartPrefix + "cloud":
                    return PartKind.Cloud;
                case PartPrefix + "tunnel":
                    return PartKind.Tunnel;
                case PartPrefix + "cannon":
                    return PartKind.Cannon;
                default:
                    return PartKind.None;
            }
        }

        /// <summary>그 레벨 파츠의 세기. 합칠 때마다 merge_bonus만큼 커진다.</summary>
        public double EffectAt(string id, int level) => Effect(id) * (1 + Effect(MergeRule) * (level - 1));

        /// <summary>그 자리에 붙은 파츠가 실제로 내는 세기. 바로 앞뒤 자리의 확성기가 키운다.</summary>
        public double EffectAt(PartSlot slot)
        {
            var id = Layout.IdAt(slot);
            if (id == null)
            {
                return 0;
            }

            var boost = KindOf(id) == PartKind.Booster ? 0 : BoosterAt(slot, -1) + BoosterAt(slot, 1);
            return EffectAt(id, Layout.LevelAt(slot)) * (1 + boost);
        }

        private double BoosterAt(PartSlot slot, int offset)
        {
            var next = new PartSlot(slot.OnRamp, slot.Index + offset);
            var id = Layout.IdAt(next);
            return KindOf(id) == PartKind.Booster ? EffectAt(id, Layout.LevelAt(next)) : 0;
        }

        // ---- 점프대 모양: 조각을 슬라이드 끝에서부터 차례로 이어 붙이고, 붙인 조각은 다른 모양으로 바꿀 수 있다 ----

        public IEnumerable<UpgradeDefinition> Pieces => _state.Catalog.Upgrades.Where(x => x.Category.StartsWith(PiecePrefix));

        public RampLayout Ramp => _state.Player.Ramp;

        public bool IsPiece(string id) => Find(id)?.Category.StartsWith(PiecePrefix) == true;

        /// <summary>조각의 종류. category가 정하고, shape_piece는 360도면 루프, 아니면 경사다. 절벽(shape_cliff)은 긴 경사다.</summary>
        public PieceKind PieceKindOf(string id)
        {
            switch (Find(id)?.Category)
            {
                case PiecePrefix + "gap":
                    return PieceKind.Gap;
                case PiecePrefix + "bowl":
                    return PieceKind.Bowl;
                case PiecePrefix + "hump":
                    return PieceKind.Hump;
                case PiecePrefix + "bigloop":
                    return PieceKind.BigLoop;
                case PiecePrefix + "twist":
                    return PieceKind.Twist;
                default:
                    return Effect(id) >= LoopAngle ? PieceKind.Loop : PieceKind.Slope;
            }
        }

        public IReadOnlyList<RampStep> RampSteps => Ramp.Pieces.Select(StepOf).ToList();

        public IReadOnlyList<RampStep> RampStepsWith(string pieceId, int at)
        {
            var steps = Ramp.Pieces.Select(StepOf).ToList();
            if (at < steps.Count)
            {
                steps[at] = StepOf(pieceId);
            }
            else
            {
                steps.Add(StepOf(pieceId));
            }

            return steps;
        }

        /// <summary>그 종류의 조각을 무사히 지나면 기본 돈에 더해지는 비율. 없으면 0.</summary>
        public double MoneyGainOf(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.Loop:
                    return Effect(LoopRule);
                case PieceKind.BigLoop:
                    return Effect(BigLoopRule);
                case PieceKind.Twist:
                    return Effect(TwistRule);
                case PieceKind.Gap:
                    return Effect(GapRule);
                case PieceKind.Hump:
                    return Effect(HumpRule);
                default:
                    return 0;
            }
        }

        private RampStep StepOf(string id)
        {
            var kind = PieceKindOf(id);
            switch (kind)
            {
                case PieceKind.Loop:
                case PieceKind.BigLoop:
                    return RampStep.Special(kind, MoneyGainOf(kind), 1);
                case PieceKind.Twist:
                    return RampStep.Special(kind, MoneyGainOf(kind), (int)Effect(id)); // 회오리의 effect_per_level은 바퀴 수
                case PieceKind.Gap:
                case PieceKind.Hump:
                case PieceKind.Bowl:
                    return RampStep.Special(kind, MoneyGainOf(kind));
                default:
                    return RampStep.Slope((float)Effect(id), Find(id)?.Category == PiecePrefix + "cliff" ? (float)Effect(CliffRule) : 1);
            }
        }

        /// <summary>한 칸을 더 잇는 값. 지금까지 이은 개수만큼 비싸진다. 칸 수에는 제한이 없다. 산 칸의 모양을 바꾸는 것은 무료다.</summary>
        public double PieceCost(string id) => Round(PiecePrice(id, Ramp.Pieces.Count));

        /// <summary>
        /// count칸을 이은 뒤의 값. ramp_late_from칸부터는 n번째 칸마다 ramp_late_growth^n을 더 곱해, 오르는 폭 자체가 커진다.
        /// 점프대는 속력에 곱해지므로 값이 일정한 배율로만 오르면 이을수록 버는 돈이 더 빨리 늘어 끝없이 폭발한다.
        /// </summary>
        private double PiecePrice(string id, int count)
        {
            var late = Math.Max(0, count + 1 - Effect(LatePieceRule));
            return Price(id, count) * Math.Pow(Math.Max(1, Effect(LatePieceGrowthRule)), late * (late + 1) / 2);
        }

        /// <summary>한 칸을 더 이을 돈이 있는가.</summary>
        public bool CanAffordPiece(string id) => _state.Player.Money >= PieceCost(id);

        /// <summary>맨 끝 조각을 떼면 돌려받는 돈.</summary>
        public double LastPieceRefund
        {
            get
            {
                var id = Ramp.Pieces.Count > 0 ? Ramp.Pieces[Ramp.Pieces.Count - 1] : null;
                return id == null || Find(id) == null ? 0 : Round(PiecePrice(id, Ramp.Pieces.Count - 1) * Effect(RefundRule));
            }
        }

        public bool TryAddPiece(string id)
        {
            if (!IsPiece(id) || !IsUnlocked(id) || !_state.Player.TrySpend(PieceCost(id)))
            {
                return false;
            }

            Ramp.Add(id);
            return true;
        }

        /// <summary>at번째 조각에 파츠가 붙어 있어서 파츠 자리가 없는 모양으로는 바꿀 수 없다.</summary>
        public bool IsHeldByPart(string id, int at) => PieceKindOf(id) != PieceKind.Slope && Layout.Has(new PartSlot(true, at));

        /// <summary>at번째 조각을 다른 모양으로 바꾼다. 돈은 들지 않는다.</summary>
        public bool TryReplacePiece(string id, int at)
        {
            if (!IsPiece(id) || !IsUnlocked(id) || at < 0 || at >= Ramp.Pieces.Count || Ramp.Pieces[at] == id || IsHeldByPart(id, at))
            {
                return false;
            }

            Ramp.Replace(at, id);
            return true;
        }

        /// <summary>맨 끝 조각에 파츠가 붙어 있다. 조각을 떼기 전에 파츠부터 떼야 한다.</summary>
        public bool LastPieceHasPart => Layout.Has(new PartSlot(true, Ramp.Pieces.Count - 1));

        /// <summary>맨 끝 조각을 뗀다. 중간 조각은 뗄 수 없다(이어진 모양이 끊어지므로).</summary>
        public bool TryRemoveLastPiece()
        {
            if (Ramp.Pieces.Count == 0 || LastPieceHasPart)
            {
                return false;
            }

            _state.Player.EarnMoney(LastPieceRefund);
            Ramp.RemoveLast();
            return true;
        }

        // ---- 해금 ----

        /// <summary>최고 거리가 from에서 to로 늘면서 새로 열린 상품·파츠·조각. 값이 있는 행만 본다(하늘에서 만나는 것 등은 뺀다).</summary>
        public IEnumerable<UpgradeDefinition> UnlockedBetween(double from, double to) =>
            _state.Catalog.Upgrades.Where(x => x.BaseCost > 0 && x.UnlockIntel > from && x.UnlockIntel <= to);
    }
}
