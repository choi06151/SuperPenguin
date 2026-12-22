using System;

namespace SkyCastle.Domain
{
    /// <summary>파츠를 붙이는 자리. 슬라이드의 몇 번째 자리이거나, 점프대의 몇 번째 조각이다.</summary>
    public readonly struct PartSlot : IEquatable<PartSlot>
    {
        public PartSlot(bool onRamp, int index)
        {
            OnRamp = onRamp;
            Index = index;
        }

        public bool OnRamp { get; }
        public int Index { get; }

        public bool Equals(PartSlot other) => OnRamp == other.OnRamp && Index == other.Index;

        public override bool Equals(object obj) => obj is PartSlot other && Equals(other);

        public override int GetHashCode() => OnRamp ? ~Index : Index;
    }
}
