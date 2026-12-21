namespace SkyCastle.UseCases
{
    /// <summary>한 접속에서 쓰는 서버 기능 묶음. 조립 단계에서만 만든다.</summary>
    public sealed class Backend
    {
        public Backend(IAuthGateway auth, ICatalogRepository catalog, IPlayerRepository players,
            ITalismanGateway talisman, ILeaderboardRepository leaderboard)
        {
            Auth = auth;
            Catalog = catalog;
            Players = players;
            Talisman = talisman;
            Leaderboard = leaderboard;
        }

        public IAuthGateway Auth { get; }
        public ICatalogRepository Catalog { get; }
        public IPlayerRepository Players { get; }
        public ITalismanGateway Talisman { get; }
        public ILeaderboardRepository Leaderboard { get; }
    }
}
