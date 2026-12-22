namespace SkyCastle.Domain
{
    /// <summary>인게임이 결과를 알리는 창구.</summary>
    public interface IRewardReceiver
    {
        FlightResult CompleteFlight(FlightReport report);
    }
}
