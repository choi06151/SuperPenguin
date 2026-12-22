namespace SkyCastle.Domain
{
    public sealed class UniversityDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public long MinIntel { get; set; }
        /// <summary>이 구간이 어느 축인가: height(높이) 또는 distance(거리).</summary>
        public string Axis { get; set; } = "distance";
    }
}
