namespace SkyCastle.Domain
{
    /// <summary>현재 플레이어와 기획 데이터. 기획 데이터는 접속 중에 갱신될 수 있다.</summary>
    public sealed class GameState
    {
        public GameState(Player player, GameCatalog catalog)
        {
            Player = player;
            Catalog = catalog;
        }

        public Player Player { get; }
        public GameCatalog Catalog { get; set; }
    }
}
