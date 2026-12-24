using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>
    /// 슬라이드와 점프대의 자리에 파츠를 붙이고 합치고 떼는 규칙. 붙일 때 바로 돈이 나가고, 떼기는 무료다.
    /// 파츠는 upgrades 표의 category가 part_로 시작하는 행이다. 수치는 모두 기획 데이터에서 읽는다.
    /// </summary>
    public sealed class PartService
    {
        private const string PartPrefix = "part_";
        private const string RefundRule = "refund_ratio";
        private const string MergeRule = "merge_bonus";

        private readonly GameState _state;
        private readonly ItemBook _items;

        public PartService(GameState state, ItemBook items)
        {
            _state = state;
            _items = items;
        }

        public IEnumerable<UpgradeDefinition> Parts => _items.InCategory(PartPrefix);

        public SlideLayout Layout => _state.Player.Layout;

        /// <summary>같은 파츠를 많이 살수록 비싸진다. 새 자리에 붙이든 합치든 같은 값이다.</summary>
        public double PlaceCost(string id) => ItemBook.Round(_items.Price(id, Layout.Count(id)));

        public bool CanAffordPart(string id) => _state.Player.Money >= PlaceCost(id);

        /// <summary>떼면 돌려받는 돈. 그 파츠에 쓴 돈 × refund_ratio.</summary>
        public double PartRefund(PartSlot slot)
        {
            var id = Layout.IdAt(slot);
            if (id == null || _items.Find(id) == null)
            {
                return 0;
            }

            var paid = 0.0;
            var count = Layout.Count(id);
            for (var i = 1; i <= Layout.LevelAt(slot); i++)
            {
                paid += _items.Price(id, count - i);
            }

            return ItemBook.Round(paid * _items.Effect(RefundRule));
        }

        /// <summary>그 자리에 같은 파츠가 있어서 붙이면 합쳐지는가.</summary>
        public bool CanMerge(string id, PartSlot slot) =>
            _items.Find(id) != null && Layout.IdAt(slot) == id && Layout.LevelAt(slot) < _items.Find(id).MaxLevel;

        public bool CanPlace(string id, PartSlot slot) =>
            _items.Find(id) != null && _items.IsUnlocked(id) && Exists(slot) && (!Layout.Has(slot) || CanMerge(id, slot))
            && CanAffordPart(id);

        /// <summary>점프대 자리는 그 조각이 있어야 있다.</summary>
        private bool Exists(PartSlot slot) => !slot.OnRamp || slot.Index < _state.Player.Ramp.Pieces.Count;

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
            switch (_items.Find(id)?.Category)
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
        public double EffectAt(string id, int level) => _items.Effect(id) * (1 + _items.Effect(MergeRule) * (level - 1));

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
    }
}
