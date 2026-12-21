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
        public const string DistanceCategory = "part_distance";
        public const string MoneyCategory = "part_money";
        private const string CategoryPrefix = "part_";
        private const string RemoveRatioRule = "part_remove_ratio";
        private const string PieceCategory = "shape_piece";
        private const string MaxPiecesRule = "ramp_max_pieces";
        private const int DefaultMaxPieces = 5;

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

        public bool CanPlace(string id, PartCell cell) =>
            Find(id) != null && !Layout.Has(cell) && _state.Player.Money >= PlaceCost(id);

        public bool TryPlace(string id, PartCell cell)
        {
            if (Find(id) == null || Layout.Has(cell) || !_state.Player.TrySpend(PlaceCost(id)))
            {
                return false;
            }

            Layout.Place(cell, id);
            return true;
        }

        public bool TryRemove(PartCell cell)
        {
            var id = Layout.IdAt(cell);
            if (id == null || !_state.Player.TrySpend(RemoveCost(id)))
            {
                return false;
            }

            Layout.Remove(cell);
            return true;
        }

        /// <summary>붙인 파츠 중 해당 종류의 효과를 모두 곱한다: Π(1 + 효과).</summary>
        public double Multiplier(string category)
        {
            var result = 1.0;
            foreach (var id in Layout.Parts.Values)
            {
                var part = Find(id);
                if (part != null && part.Category == category)
                {
                    result *= 1 + part.EffectPerLevel;
                }
            }

            return result;
        }

        // ---- 점프대 모양: 조각을 슬라이드 끝에서부터 차례로 이어 붙인다 ----

        public IEnumerable<UpgradeDefinition> Pieces => _state.Catalog.Upgrades.Where(x => x.Category == PieceCategory);

        public RampLayout Ramp => _state.Player.Ramp;

        public bool IsPiece(string id) => Find(id)?.Category == PieceCategory;

        public int MaxPieces => (int)(_state.Catalog.FindUpgrade(MaxPiecesRule)?.EffectPerLevel ?? DefaultMaxPieces);

        public IReadOnlyList<float> RampAngles =>
            Ramp.Pieces.Select(id => (float)(Find(id)?.EffectPerLevel ?? 0)).ToList();

        public long PieceCost(string id) => Round(Find(id).BaseCost * Math.Pow(Find(id).CostGrowth, Ramp.Count(id)));

        public long PieceRemoveCost(string id)
        {
            var ratio = _state.Catalog.FindUpgrade(RemoveRatioRule)?.EffectPerLevel ?? 1;
            return Round(Find(id).BaseCost * Math.Pow(Find(id).CostGrowth, Ramp.Count(id) - 1) * ratio);
        }

        public bool IsRampFull => Ramp.Pieces.Count >= MaxPieces;

        public bool CanAddPiece(string id) =>
            IsPiece(id) && !IsRampFull && _state.Player.Money >= PieceCost(id);

        public bool TryAddPiece(string id)
        {
            if (!IsPiece(id) || IsRampFull || !_state.Player.TrySpend(PieceCost(id)))
            {
                return false;
            }

            Ramp.Add(id);
            return true;
        }

        /// <summary>맨 끝 조각을 뗀다. 중간 조각은 뗄 수 없다(이어진 모양이 끊어지므로).</summary>
        public bool TryRemoveLastPiece()
        {
            if (Ramp.Pieces.Count == 0)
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
