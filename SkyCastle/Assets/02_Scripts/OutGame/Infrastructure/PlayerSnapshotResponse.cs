using SkyCastle.Domain;

namespace SkyCastle.Infrastructure
{
    /// <summary>부적 응답은 플레이어 필드에 판정 결과가 함께 온다.</summary>
    internal class PlayerSnapshotResponse
    {
        public long Money { get; set; }
        public long Intel { get; set; }
        public int TalismanLevel { get; set; }
        public int Version { get; set; }

        public static implicit operator PlayerSnapshot(PlayerSnapshotResponse response) => new PlayerSnapshot
        {
            Money = response.Money,
            Intel = response.Intel,
            TalismanLevel = response.TalismanLevel,
            Version = response.Version,
        };
    }
}
