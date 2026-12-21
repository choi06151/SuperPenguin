using System.Collections.Generic;

namespace SkyCastle.Domain
{
    public sealed class Leaderboard
    {
        public List<RankEntry> Top { get; set; } = new List<RankEntry>();
        public RankEntry Me { get; set; }
    }
}
