namespace SkyCastle.Domain
{
    /// <summary>강화의 레벨. 겉모습이 레벨을 따라 바뀐다.</summary>
    public interface IUpgradeLevels
    {
        /// <summary>사지 않았으면 0.</summary>
        int UpgradeLevel(string id);
    }
}
