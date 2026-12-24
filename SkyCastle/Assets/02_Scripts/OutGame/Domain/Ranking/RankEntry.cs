namespace SkyCastle.Domain
{
    /// <summary>순위표의 한 줄.</summary>
    public sealed class RankEntry
    {
        public string Nickname { get; set; }
        /// <summary>최고 거리(m).</summary>
        public double Distance { get; set; }
        /// <summary>순위. 1등이 슈퍼 펭귄이다.</summary>
        public int Rank { get; set; }
    }
}
