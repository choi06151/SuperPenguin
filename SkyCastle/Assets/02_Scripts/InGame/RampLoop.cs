namespace SkyCastle.InGame
{
    /// <summary>점프대 길에 낀 360도 루프. 번호는 점프대 길의 점 번호다.</summary>
    public readonly struct RampLoop
    {
        public RampLoop(int start, int end, float radius)
        {
            Start = start;
            End = end;
            Radius = radius;
        }

        public int Start { get; }
        public int End { get; }
        public float Radius { get; }
    }
}
