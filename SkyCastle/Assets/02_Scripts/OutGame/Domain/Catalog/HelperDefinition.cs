namespace SkyCastle.Domain
{
    public sealed class HelperDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public long UnlockCost { get; set; }
        public double CostGrowth { get; set; }
        public double IntervalSec { get; set; }
        public double Power { get; set; }
    }
}
