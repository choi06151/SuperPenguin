namespace SkyCastle.Domain
{
    public sealed class UniversityDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public double MinIntel { get; set; }
        /// <summary>이 구간이 어느 축인가: height(높이), distance(거리), title(최고 거리로 받는 칭호).</summary>
        public string Axis { get; set; } = "distance";
    }
}
