using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 점프대 조각을 슬라이드 끝에서부터 차례로 잇고, 이은 조각의 모양을 바꾸는 규칙. 이을 때 바로 돈이 나가고, 모양을 바꾸거나 떼는 것은 무료다.
    /// 조각은 upgrades 표의 category가 shape_로 시작하는 행이다. 수치는 모두 기획 데이터에서 읽는다.
    /// </summary>
    public sealed class RampService : IRampShape
    {
        private const string PiecePrefix = "shape_";
        private const string RefundRule = "refund_ratio";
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
        private readonly ItemBook _items;

        public RampService(GameState state, ItemBook items)
        {
            _state = state;
            _items = items;
        }

        public IEnumerable<UpgradeDefinition> Pieces => _items.InCategory(PiecePrefix);

        public RampLayout Ramp => _state.Player.Ramp;

        public bool IsPiece(string id) => _items.Find(id)?.Category.StartsWith(PiecePrefix) == true;

        /// <summary>조각의 종류. category가 정하고, shape_piece는 360도면 루프, 아니면 경사다. 절벽(shape_cliff)은 긴 경사다.</summary>
        public PieceKind PieceKindOf(string id)
        {
            switch (_items.Find(id)?.Category)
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
                    return _items.Effect(id) >= LoopAngle ? PieceKind.Loop : PieceKind.Slope;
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
                    return _items.Effect(LoopRule);
                case PieceKind.BigLoop:
                    return _items.Effect(BigLoopRule);
                case PieceKind.Twist:
                    return _items.Effect(TwistRule);
                case PieceKind.Gap:
                    return _items.Effect(GapRule);
                case PieceKind.Hump:
                    return _items.Effect(HumpRule);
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
                    return RampStep.Special(kind, MoneyGainOf(kind), (int)_items.Effect(id)); // 회오리의 effect_per_level은 바퀴 수
                case PieceKind.Gap:
                case PieceKind.Hump:
                case PieceKind.Bowl:
                    return RampStep.Special(kind, MoneyGainOf(kind));
                default:
                    return RampStep.Slope((float)_items.Effect(id), _items.Find(id)?.Category == PiecePrefix + "cliff" ? (float)_items.Effect(CliffRule) : 1);
            }
        }

        /// <summary>한 칸을 더 잇는 값. 지금까지 이은 개수만큼 비싸진다. 칸 수에는 제한이 없다. 산 칸의 모양을 바꾸는 것은 무료다.</summary>
        public double PieceCost(string id) => ItemBook.Round(PiecePrice(id, Ramp.Pieces.Count));

        /// <summary>
        /// count칸을 이은 뒤의 값. ramp_late_from칸부터는 n번째 칸마다 ramp_late_growth^n을 더 곱해, 오르는 폭 자체가 커진다.
        /// 점프대는 속력에 곱해지므로 값이 일정한 배율로만 오르면 이을수록 버는 돈이 더 빨리 늘어 끝없이 폭발한다.
        /// </summary>
        private double PiecePrice(string id, int count)
        {
            var late = Math.Max(0, count + 1 - _items.Effect(LatePieceRule));
            return _items.Price(id, count) * Math.Pow(Math.Max(1, _items.Effect(LatePieceGrowthRule)), late * (late + 1) / 2);
        }

        /// <summary>한 칸을 더 이을 돈이 있는가.</summary>
        public bool CanAffordPiece(string id) => _state.Player.Money >= PieceCost(id);

        /// <summary>맨 끝 조각을 떼면 돌려받는 돈.</summary>
        public double LastPieceRefund
        {
            get
            {
                var id = Ramp.Pieces.Count > 0 ? Ramp.Pieces[Ramp.Pieces.Count - 1] : null;
                return id == null || _items.Find(id) == null ? 0 : ItemBook.Round(PiecePrice(id, Ramp.Pieces.Count - 1) * _items.Effect(RefundRule));
            }
        }

        public bool TryAddPiece(string id)
        {
            if (!IsPiece(id) || !_items.IsUnlocked(id) || !_state.Player.TrySpend(PieceCost(id)))
            {
                return false;
            }

            Ramp.Add(id);
            return true;
        }

        /// <summary>at번째 조각에 파츠가 붙어 있어서 파츠 자리가 없는 모양으로는 바꿀 수 없다.</summary>
        public bool IsHeldByPart(string id, int at) => PieceKindOf(id) != PieceKind.Slope && _state.Player.Layout.Has(new PartSlot(true, at));

        /// <summary>at번째 조각을 다른 모양으로 바꾼다. 돈은 들지 않는다.</summary>
        public bool TryReplacePiece(string id, int at)
        {
            if (!IsPiece(id) || !_items.IsUnlocked(id) || at < 0 || at >= Ramp.Pieces.Count || Ramp.Pieces[at] == id || IsHeldByPart(id, at))
            {
                return false;
            }

            Ramp.Replace(at, id);
            return true;
        }

        /// <summary>맨 끝 조각에 파츠가 붙어 있다. 조각을 떼기 전에 파츠부터 떼야 한다.</summary>
        public bool LastPieceHasPart => _state.Player.Layout.Has(new PartSlot(true, Ramp.Pieces.Count - 1));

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
    }
}
