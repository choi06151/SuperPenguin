namespace SkyCastle.Presentation
{
    public readonly struct ShopCardModel
    {
        public ShopCardModel(string title, string detail, bool canBuy)
        {
            Title = title;
            Detail = detail;
            CanBuy = canBuy;
        }

        public string Title { get; }
        public string Detail { get; }
        public bool CanBuy { get; }
    }
}
