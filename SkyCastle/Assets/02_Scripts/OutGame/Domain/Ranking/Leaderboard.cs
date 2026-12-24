using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>실시간 순위표. 로그인하지 않았거나 아직 기록이 없으면 Me가 null이다.</summary>
    public sealed class Leaderboard
    {
        /// <summary>최고 거리 순위의 앞쪽.</summary>
        public List<RankEntry> Distance { get; set; } = new List<RankEntry>();
        public RankEntry Me { get; set; }
        /// <summary>기록이 있는 사람 수.</summary>
        public int Total { get; set; }

        /// <summary>지금 내가 거리 1등인가.</summary>
        public bool IsMeFirst => Me != null && Me.Rank == 1;
    }
}
