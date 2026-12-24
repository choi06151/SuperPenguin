using System;
using System.Collections.Generic;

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

        /// <summary>그 행의 effect_per_level. 강화의 효과나 규칙의 값이다. 없으면 0.</summary>
        public double EffectOf(string id) => FindUpgrade(id)?.EffectPerLevel ?? 0;
    }
}
