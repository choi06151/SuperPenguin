using SkyCastle.Domain;

namespace SkyCastle.InGame
{
    /// <summary>이번 발사에서 펭귄이 지나갈 파츠와 그 자리(길의 점 번호).</summary>
    public readonly struct PartPass
    {
        public PartPass(PartView view, PartKind kind, double effect, int index)
        {
            View = view;
            Kind = kind;
            Effect = effect;
            Index = index;
        }

        public PartView View { get; }
        public PartKind Kind { get; }
        public double Effect { get; }
        public int Index { get; }
    }
}
