namespace SkyCastle.Domain
{
    public sealed class UpgradeDefinition
    {
        public string Id { get; set; }
        public string Category { get; set; }
        public string Name { get; set; }
        public long BaseCost { get; set; }
        public double CostGrowth { get; set; }
        public int MaxLevel { get; set; }
        public double EffectPerLevel { get; set; }
    }
}
