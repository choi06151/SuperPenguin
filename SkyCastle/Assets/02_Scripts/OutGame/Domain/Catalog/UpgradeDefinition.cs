namespace SkyCastle.Domain
{
    public sealed class UpgradeDefinition
    {
        public string Id { get; set; }
        public string Category { get; set; }
        public string Name { get; set; }
        public double BaseCost { get; set; }
        public double CostGrowth { get; set; }
        public int MaxLevel { get; set; }
        public double EffectPerLevel { get; set; }

        /// <summary>이 거리(m)를 한 번이라도 넘어야 상점에 열린다. 상점의 같은 카테고리 안에서 항목이 차례로 열리게 한다.</summary>
        public double UnlockIntel { get; set; }
    }
}
