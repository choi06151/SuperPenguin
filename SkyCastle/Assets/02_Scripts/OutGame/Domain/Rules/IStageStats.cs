namespace SkyCastle.Domain
{
    /// <summary>인게임이 읽는 게임 상태.</summary>
    public interface IStageStats
    {
        long FlightDistance { get; }
        int UpgradeLevel(string id);
        /// <summary>해당 거리가 속한 구간 번호. 0부터.</summary>
        int ZoneIndex(double distance);
    }
}
