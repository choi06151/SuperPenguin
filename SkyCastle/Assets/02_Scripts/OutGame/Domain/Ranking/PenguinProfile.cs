using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>놀러 가서 보는 다른 펭귄의 모습. 겉모습을 정하는 것만 담고, 가진 돈은 담지 않는다.</summary>
    public sealed class PenguinProfile
    {
        public string Nickname { get; set; }
        /// <summary>최고 거리(m).</summary>
        public double Distance { get; set; }
        /// <summary>강화 레벨, 점프대 조각, 파츠. Player의 저장과 같은 모양이다.</summary>
        public Dictionary<string, int> Upgrades { get; set; } = new Dictionary<string, int>();

        /// <summary>이 펭귄의 무대를 그릴 수 있는 상태. 내 상태와는 따로여서 무엇을 해도 저장되지 않는다.</summary>
        public GameState ToState(GameCatalog catalog) =>
            new GameState(new Player(new PlayerSnapshot { Intel = Distance, Upgrades = Upgrades }), catalog);
    }
}
