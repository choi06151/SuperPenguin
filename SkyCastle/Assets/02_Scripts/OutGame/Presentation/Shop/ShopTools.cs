using SkyCastle.Domain;

namespace SkyCastle.Presentation
{
    /// <summary>상점의 탭들이 함께 쓰는 것 묶음. 조립 단계에서 만든다.</summary>
    public sealed class ShopTools
    {
        public ShopTools(IShopView view, INoticeView notices, ISoundPlayer sounds, ItemBook items, NewItems news, IFlightForecaster forecaster)
        {
            View = view;
            Notices = notices;
            Sounds = sounds;
            Items = items;
            News = news;
            Forecaster = forecaster;
        }

        public IShopView View { get; }
        public INoticeView Notices { get; }
        public ISoundPlayer Sounds { get; }
        public ItemBook Items { get; }
        public NewItems News { get; }
        public IFlightForecaster Forecaster { get; }
    }
}
