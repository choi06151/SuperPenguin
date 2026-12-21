using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>서버에서 내려받는 기획 데이터.</summary>
    public sealed class GameCatalog
    {
        public List<UpgradeDefinition> Upgrades { get; set; }
        public List<DropDefinition> DropItems { get; set; }
        public List<HelperDefinition> Helpers { get; set; }
        public List<TalismanDefinition> TalismanLevels { get; set; }
        public List<UniversityDefinition> Universities { get; set; }
        public DateTimeOffset ExamAt { get; set; }
        public DateTimeOffset ServerNow { get; set; }

        public UpgradeDefinition FindUpgrade(string id) => Upgrades.Find(x => x.Id == id);

        public HelperDefinition FindHelper(string id) => Helpers.Find(x => x.Id == id);

        public TalismanDefinition FindTalisman(int level) => TalismanLevels.Find(x => x.Level == level);

        public UniversityDefinition UniversityFor(long intel) =>
            Universities.Where(x => x.MinIntel <= intel).OrderByDescending(x => x.MinIntel).First();

        public UniversityDefinition NextUniversity(long intel) =>
            Universities.Where(x => x.MinIntel > intel).OrderBy(x => x.MinIntel).FirstOrDefault();

        /// <summary>지금까지 넘은 합격선의 개수.</summary>
        public int UniversityTier(long intel) => Universities.Count(x => x.MinIntel <= intel);
    }
}
