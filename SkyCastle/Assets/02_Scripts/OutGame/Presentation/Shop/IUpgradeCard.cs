namespace SkyCastle.Presentation
{
    /// <summary>강화 카드.</summary>
    public interface IUpgradeCard : IItemCard
    {
        void Show(string title, string level, string effect, string cost, bool isAffordable);
    }
}
