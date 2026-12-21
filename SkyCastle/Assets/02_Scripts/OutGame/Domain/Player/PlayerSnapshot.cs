using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>저장·전송용 상태. 동작은 Player가 가진다.</summary>
    public sealed class PlayerSnapshot
    {
        public long Money { get; set; }
        public long Intel { get; set; }
        public Dictionary<string, int> Upgrades { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> Helpers { get; set; } = new Dictionary<string, int>();
        public int TalismanLevel { get; set; } = -1;
        public int Version { get; set; }
    }
}
