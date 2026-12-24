namespace SkyCastle.Domain
{
    /// <summary>발사하면 어디까지 가는지 미리 계산해 주는 곳. 길의 모양은 무대가 알고 있어 인게임이 구현한다.</summary>
    public interface IFlightForecaster
    {
        /// <summary>지금 강화와 점프대로 발사하면 어디까지 가는지.</summary>
        FlightForecast Forecast();

        /// <summary>강화 상태가 stats였다면 어디까지 가는지. 강화를 사기 전에 견주어 볼 때 쓴다.</summary>
        FlightForecast Forecast(IStageStats stats);

        /// <summary>at번째 조각을 pieceId로 바꾸거나(at이 조각 수면 끝에 붙이고) 발사하면 어디까지 가는지.</summary>
        FlightForecast Forecast(string pieceId, int at);
    }
}
