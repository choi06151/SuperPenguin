using System;
using SkyCastle.Domain;

namespace SkyCastle.Presentation
{
    /// <summary>상점 탭 하나가 하는 일. 탭을 늘리려면 이것을 이은 클래스를 만들어 ShopPresenter에 넘긴다.</summary>
    public abstract class ShopSection
    {
        private readonly ShopTools _tools;

        protected ShopSection(ShopTools tools) => _tools = tools;

        /// <summary>탭이 열렸는지 알린다. 바뀌지 않았어도 화면이 달라질 때마다 다시 알린다.</summary>
        public event Action<bool> Toggled;

        /// <summary>샀거나 붙였거나 떼었다. 돈과 카드를 다시 적고 저장해야 한다.</summary>
        public event Action Changed;

        /// <summary>맡은 탭의 카테고리.</summary>
        public abstract string Category { get; }

        /// <summary>탭을 열었을 때 적는 안내.</summary>
        public abstract string Guide { get; }

        /// <summary>끌어다 무대에 놓는 카드의 수. 0이면 누르는 카드다.</summary>
        public virtual int DragCards => 0;

        protected IShopView View => _tools.View;
        protected INoticeView Notices => _tools.Notices;
        protected ISoundPlayer Sounds => _tools.Sounds;
        protected ItemBook Items => _tools.Items;
        protected NewItems News => _tools.News;
        protected IFlightForecaster Forecaster => _tools.Forecaster;

        /// <summary>이 탭에서 파는 상품인가.</summary>
        public abstract bool Holds(string id);

        /// <summary>카드를 다시 적는다. 닫혀 있으면 카드를 숨긴다.</summary>
        public abstract void Refresh(bool isOpen);

        public void SetOpen(bool isOpen) => Toggled?.Invoke(isOpen);

        protected void NotifyChanged() => Changed?.Invoke();

        /// <summary>할 수 없는 일이다. 까닭을 알려 준다.</summary>
        protected void Refuse(string reason)
        {
            Sounds.Play(SoundId.Deny);
            Notices.ShowMessage(reason);
        }

        /// <summary>기획 데이터에 없는 상품과 닫힌 탭의 카드를 숨기고 NEW 딱지를 붙인다. 적을 것이 남았으면 true.</summary>
        protected bool Prepare(IItemCard card, bool isOpen)
        {
            var isShown = isOpen && Holds(card.ItemId);
            card.SetVisible(isShown);
            card.SetNew(News.Contains(card.ItemId));
            return isShown;
        }

        /// <summary>기획 데이터에 없으면 id를 그대로 적는다.</summary>
        protected string NameOf(string id) => Items.Find(id)?.Name ?? id;

        protected string UnlockDistance(string id) => NumberFormat.Distance(Items.Find(id).UnlockIntel);

        protected static string RefundText(double refund) => refund > 0 ? $"  {NumberFormat.Earned(refund)}" : "";

        protected static string MissingDataMessage(string what) =>
            $"서버에 {what} 데이터가 없어요\nserver/sql의 마지막 파일을 Supabase에서 실행해 주세요";
    }
}
