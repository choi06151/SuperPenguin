using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 파츠를 붙이고 떼는 규칙. 붙일 때 바로 돈이 나가고, 뗄 때도 돈이 든다.
    /// 파츠는 upgrades 표의 category가 part_로 시작하는 행이다. 수치는 모두 기획 데이터에서 읽는다.
    /// </summary>
    public sealed class BuildService : IRampShape
    {
        private const string SpeedCategory = "part_distance";
        private const string SpringCategory = "part_spring";
        private const string SpinCategory = "part_spin";
        private const string CategoryPrefix = "part_";
        private const string RemoveRatioRule = "part_remove_ratio";
        private const string PieceCategory = "shape_piece";

        private readonly GameState _state;

        public BuildService(GameState state) => _state = state;

        public IEnumerable<UpgradeDefinition> Parts =>
            _state.Catalog.Upgrades.Where(x => x.Category.StartsWith(CategoryPrefix));

        public SlideLayout Layout => _state.Player.Layout;

        public UpgradeDefinition Find(string id) => _state.Catalog.FindUpgrade(id);

        /// <summary>이미 붙인 같은 파츠가 많을수록 비싸진다: base_cost × cost_growth^붙인 개수.</summary>
        public long PlaceCost(string id) => Round(Find(id).BaseCost * Math.Pow(Find(id).CostGrowth, Layout.Count(id)));

        /// <summary>뗄 때는 지금 붙인 값의 일부만 든다. 비율은 part_remove_ratio 행.</summary>
        public long RemoveCost(string id)
        {
            var ratio = _state.Catalog.FindUpgrade(RemoveRatioRule)?.EffectPerLevel ?? 1;
            return Round(Find(id).BaseCost * Math.Pow(Find(id).CostGrowth, Layout.Count(id) - 1) * ratio);
        }

        public bool CanPlace(string id, PartSlot slot) =>
            Find(id) != null && Exists(slot) && !Layout.Has(slot) && _state.Player.Money >= PlaceCost(id);

        /// <summary>점프대 자리는 그 조각이 있어야 있다.</summary>
        private bool Exists(PartSlot slot) => !slot.OnRamp || slot.Index < Ramp.Pieces.Count;

        public bool TryPlace(string id, PartSlot slot)
        {
            if (Find(id) == null || !Exists(slot) || Layout.Has(slot) || !_state.Player.TrySpend(PlaceCost(id)))
            {
                return false;
            }

            Layout.Place(slot, id);
            return true;
        }

        public bool TryRemove(PartSlot slot)
        {
            var id = Layout.IdAt(slot);
            if (id == null || !_state.Player.TrySpend(RemoveCost(id)))
            {
                return false;
            }

            Layout.Remove(slot);
            return true;
        }

        public PartKind KindOf(string id)
        {
            switch (Find(id)?.Category)
            {
                case SpeedCategory:
                    return PartKind.Speed;
                case SpringCategory:
                    return PartKind.Spring;
                case SpinCategory:
                    return PartKind.Spin;
                default:
                    return PartKind.None;
            }
        }

        // ---- 점프대 모양: 조각을 슬라이드 끝에서부터 차례로 이어 붙인다 ----

        public IEnumerable<UpgradeDefinition> Pieces => _state.Catalog.Upgrades.Where(x => x.Category == PieceCategory);

        public RampLayout Ramp => _state.Player.Ramp;

        private const double LoopAngle = 360;
        private const string BonusPrefix = "bonus_";
        private const string ComboRule = "combo_bonus";
        private const string LoopRule = "loop_bonus";

        /// <summary>한 바퀴 도는 360도 루프 조각인가.</summary>
        public bool IsLoop(string id) => IsPiece(id) && Find(id).EffectPerLevel >= LoopAngle;

        public bool IsPiece(string id) => Find(id)?.Category == PieceCategory;

        public IReadOnlyList<RampStep> RampSteps => BuildSteps(Ramp.Pieces);

        public IReadOnlyList<RampStep> RampStepsWith(string pieceId) => BuildSteps(Ramp.Pieces.Append(pieceId));

        /// <summary>
        /// 내리막은 속력, 오르막은 점프력, 평평한 판은 파츠, 루프는 돈에 장점이 있다. 세기는 bonus_조각id 행이다.
        /// 같은 조각을 또 붙이면 1/2, 1/3…로 줄어 여러 조각을 섞는 쪽이 낫고,
        /// 내리막과 오르막을 번갈아 이으면 콤보로 combo_bonus만큼 커진다.
        /// </summary>
        private List<RampStep> BuildSteps(IEnumerable<string> pieces)
        {
            var steps = new List<RampStep>();
            var counts = new Dictionary<string, int>();
            var previous = 0f;
            foreach (var id in pieces)
            {
                counts.TryGetValue(id, out var count);
                counts[id] = count + 1;
                var angle = (float)(Find(id)?.EffectPerLevel ?? 0);
                var isLoop = angle >= LoopAngle;
                var combo = isLoop || angle * previous >= 0 ? RampCombo.None
                    : angle > 0 ? RampCombo.SkiJump : RampCombo.Coaster;
                var gain = Effect(BonusPrefix + id) / (count + 1) * (combo == RampCombo.None ? 1 : 1 + Effect(ComboRule));
                steps.Add(new RampStep(angle, angle < 0 ? gain : 0, angle > 0 && !isLoop ? gain : 0,
                    angle == 0 ? Effect(BonusPrefix + id) : 0, isLoop ? Effect(LoopRule) : 0, combo));
                previous = isLoop ? 0 : angle;
            }

            return steps;
        }

        private double Effect(string id) => Find(id)?.EffectPerLevel ?? 0;

        /// <summary>조각은 종류와 상관없이 지금까지 이은 개수만큼 비싸진다. 어느 조각을 고를지가 중요해진다.</summary>
        public long PieceCost(string id) => PieceCost(id, Ramp.Pieces.Count);

        private long PieceCost(string id, int count) => Round(Find(id).BaseCost * Math.Pow(Find(id).CostGrowth, count));

        public long PieceRemoveCost(string id)
        {
            var ratio = _state.Catalog.FindUpgrade(RemoveRatioRule)?.EffectPerLevel ?? 1;
            return Round(Find(id).BaseCost * Math.Pow(Find(id).CostGrowth, Ramp.Pieces.Count - 1) * ratio);
        }

        public bool CanAddPiece(string id) =>
            IsPiece(id) && _state.Player.Money >= PieceCost(id);

        public bool TryAddPiece(string id)
        {
            if (!IsPiece(id) || !_state.Player.TrySpend(PieceCost(id)))
            {
                return false;
            }

            Ramp.Add(id);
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

            var id = Ramp.Pieces[Ramp.Pieces.Count - 1];
            if (!_state.Player.TrySpend(PieceRemoveCost(id)))
            {
                return false;
            }

            Ramp.RemoveLast();
            return true;
        }

        private static long Round(double cost) => (long)Math.Round(Math.Min(cost, Player.Limit));
    }
}
