namespace SkyCastle.Domain
{
    /// <summary>자리에 붙은 파츠와 레벨. 같은 파츠를 합칠 때마다 레벨이 오른다.</summary>
    public readonly struct PlacedPart
    {
        public PlacedPart(string id, int level)
        {
            Id = id;
            Level = level;
        }

        public string Id { get; }
        public int Level { get; }
    }
}
