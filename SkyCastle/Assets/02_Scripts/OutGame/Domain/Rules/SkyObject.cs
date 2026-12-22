namespace SkyCastle.Domain
{
    /// <summary>하늘에서 만나는 것 하나(갈매기, 비행기, 운석 등).</summary>
    public sealed class SkyObject
    {
        public SkyObject(string id, string name, SkyKind kind, double power)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Power = power;
        }

        public string Id { get; }
        public string Name { get; }
        public SkyKind Kind { get; }
        /// <summary>Up·Forward는 지치지 않은 날갯짓 몇 번만큼의 힘인가, Money는 기본 돈에 대한 비율, Bad는 잃는 속력의 비율.</summary>
        public double Power { get; }
    }
}
