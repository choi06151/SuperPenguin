namespace SkyCastle.Presentation
{
    /// <summary>상점 카드 하나. 새 상품 종류는 이 인터페이스를 구현해 추가한다.</summary>
    public interface IShopItem
    {
        ShopCardModel Read();
        bool TryBuy();
    }
}
