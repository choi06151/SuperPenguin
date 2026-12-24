namespace SkyCastle.Presentation
{
    /// <summary>상점에 놓인 카드 한 장. 어떤 상품인지는 씬에서 정해 둔다.</summary>
    public interface IItemCard
    {
        string ItemId { get; }

        void SetVisible(bool isVisible);

        /// <summary>새로 열린 상품이면 NEW 딱지를 붙인다.</summary>
        void SetNew(bool isNew);

        /// <summary>아직 열리지 않았다. condition은 여는 조건.</summary>
        void ShowLocked(string condition);
    }
}
