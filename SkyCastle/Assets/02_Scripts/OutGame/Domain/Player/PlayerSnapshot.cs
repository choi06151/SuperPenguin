using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>저장·전송용 상태. 동작은 Player가 가진다.</summary>
    public sealed class PlayerSnapshot
    {
        public double Money { get; set; }
        /// <summary>최고 거리(m).</summary>
        public double Intel { get; set; }
        /// <summary>최고 높이(m).</summary>
        public double BestHeight { get; set; }
        public Dictionary<string, int> Upgrades { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> Helpers { get; set; } = new Dictionary<string, int>();
        public int Version { get; set; }
    }
}
