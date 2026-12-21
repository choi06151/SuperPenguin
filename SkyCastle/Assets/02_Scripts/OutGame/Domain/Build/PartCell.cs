using System;

namespace SkyCastle.Domain
{
    /// <summary>슬라이드 배치 격자의 칸 하나.</summary>
    public readonly struct PartCell : IEquatable<PartCell>
    {
        public PartCell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public bool Equals(PartCell other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is PartCell other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Y;
    }
}
