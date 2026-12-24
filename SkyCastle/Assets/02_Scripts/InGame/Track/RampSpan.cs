using SkyCastle.Domain;

namespace SkyCastle.InGame
{
    /// <summary>점프대 길에서 특별한 일이 일어나는 구간(루프, 끊어진 다리, 낙타등의 봉우리). 번호는 점프대 길의 점 번호다.</summary>
    public readonly struct RampSpan
    {
        public RampSpan(PieceKind kind, int start, int end, float size, float sink = 0, bool last = true)
        {
            Kind = kind;
            Start = start;
            End = end;
            Size = size;
            Sink = sink;
            Last = last;
        }

        public PieceKind Kind { get; }
        public int Start { get; }
        public int End { get; }
        /// <summary>루프는 반지름, 끊어진 다리는 너비(유닛).</summary>
        public float Size { get; }
        /// <summary>루프를 도는 동안 내려간 높이(유닛). 회오리만 있다.</summary>
        public float Sink { get; }
        /// <summary>조각의 마지막 구간인가. 낙타등은 봉우리마다 구간이 있고, 보너스는 마지막에 한 번만 알린다.</summary>
        public bool Last { get; }
        /// <summary>끊어진 다리를 못 건널 때 떨어지기 시작하는 점.</summary>
        public int Middle => (Start + End) / 2;
        /// <summary>빙 도는 구간인가. 속력이 모자라면 떨어진다.</summary>
        public bool IsLoop => Kind == PieceKind.Loop || Kind == PieceKind.BigLoop || Kind == PieceKind.Twist;
    }
}
