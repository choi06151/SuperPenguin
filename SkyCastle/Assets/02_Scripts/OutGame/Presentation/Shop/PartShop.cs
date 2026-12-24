using System;
using System.Linq;
using SkyCastle.Domain;

namespace SkyCastle.Presentation
{
    /// <summary>파츠 탭. 슬라이드와 점프대의 자리에 파츠를 붙이고 합치고 뗀다.</summary>
    public sealed class PartShop : ShopSection
    {
        private readonly PartService _parts;

        public PartShop(ShopTools tools, PartService parts)
            : base(tools) => _parts = parts;

        /// <summary>붙인 파츠가 바뀌었다. 그림을 다시 그린다.</summary>
        public event Action LayoutChanged;

        public override string Category => "part";

        public override int DragCards => View.PartCards.Count;

        public override string Guide =>
            !_parts.Parts.Any() ? MissingDataMessage("파츠")
            : _parts.Layout.Parts.Count > 0 ? "" : "끌어서 빈 자리에 붙여요\n같은 파츠는 합치고, 누르면 해체";

        public override bool Holds(string id) => _parts.KindOf(id) != PartKind.None;

        public override void Refresh(bool isOpen)
        {
            foreach (var card in View.PartCards)
            {
                if (!Prepare(card, isOpen))
                {
                    continue;
                }

                var id = card.ItemId;
                if (Items.IsUnlocked(id))
                {
                    card.Show(NameOf(id), EffectText(id, 1), NumberFormat.Money(_parts.PlaceCost(id)), _parts.CanAffordPart(id));
                }
                else
                {
                    card.ShowLocked($"{UnlockDistance(id)}부터");
                }
            }
        }

        /// <summary>파츠를 장착 자리에 붙이거나, 같은 파츠와 합친다. 돈이 바로 나간다.</summary>
        public void Place(string id, PartSlot slot)
        {
            if (!_parts.TryPlace(id, slot))
            {
                Refuse(WhyNot(id, slot));
                return;
            }

            News.Forget(id);
            var level = _parts.Layout.LevelAt(slot);
            Sounds.Play(level > 1 ? SoundId.Upgrade : SoundId.Place, 0.9f + 0.1f * level); // 합칠수록 높아진다
            Notices.ShowMessage(level > 1
                ? $"<size=72>합체! {NameOf(id)} Lv.{level}</size>\n{EffectText(id, level - 1)} > <color=#F2C14E>{EffectText(id, level)}</color>"
                : $"{NameOf(id)} 설치!\n{PartNotes.Of(_parts.KindOf(id)).Hint}");
            NotifyLayoutChanged();
        }

        /// <summary>파츠를 자리가 아닌 곳에 놓았다.</summary>
        public void ShowMissedSlot() => Refuse("슬라이드의 노란 + 자리에\n끌어다 놓아 주세요");

        /// <summary>붙인 파츠를 뗀다.</summary>
        public void Remove(PartSlot slot)
        {
            var id = _parts.Layout.IdAt(slot);
            if (id == null)
            {
                return;
            }

            var refund = _parts.PartRefund(slot);
            _parts.TryRemove(slot);
            Sounds.Play(SoundId.Remove);
            Notices.ShowMessage($"{NameOf(id)} 해체{RefundText(refund)}");
            NotifyLayoutChanged();
        }

        private void NotifyLayoutChanged()
        {
            LayoutChanged?.Invoke();
            NotifyChanged();
        }

        private string WhyNot(string id, PartSlot slot) =>
            !_parts.Layout.Has(slot) || _parts.CanMerge(id, slot) ? "돈이 모자라요"
            : _parts.Layout.IdAt(slot) == id ? "더 합칠 수 없어요" : "다른 파츠가 있어요\n같은 파츠끼리만 합쳐져요";

        /// <summary>그 레벨 파츠의 효과를 짧게.</summary>
        private string EffectText(string id, int level) => PartNotes.Of(_parts.KindOf(id)).EffectText(_parts.EffectAt(id, level));
    }
}
