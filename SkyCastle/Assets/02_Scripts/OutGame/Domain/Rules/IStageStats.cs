namespace SkyCastle.Domain
{
    /// <summary>한 판에 쓰이는 플레이어의 능력치 전부. 일부만 쓰는 곳은 필요한 인터페이스만 받는다.</summary>
    public interface IStageStats : ILaunchStats, IFlightStats, IUpgradeLevels, IPartStats
    {
    }
}
