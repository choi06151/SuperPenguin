namespace SkyCastle.Domain
{
    public sealed class DropDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public long Money { get; set; }
        public long Intel { get; set; }
        public int Weight { get; set; }
        public int UnlockLevel { get; set; }
        public string Effect { get; set; }
    }
}
