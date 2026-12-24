namespace SkyCastle.Presentation
{
    /// <summary>상점 위의 탭. 카테고리는 씬에서 정해 둔다.</summary>
    public interface IShopTab
    {
        string Category { get; }

        void SetSelected(bool isSelected);

        /// <summary>안에 새로 열린 상품이 있는지.</summary>
        void SetNew(bool isNew);
    }
}
