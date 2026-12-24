namespace SkyCastle.Domain
{
    /// <summary>이번 비행에서 강화와 파츠 덕분에 더 간 거리(m).</summary>
    public readonly struct BoostMeters
    {
        public BoostMeters(double wind, double wing, double jet, double cloud)
        {
            Wind = wind;
            Wing = wing;
            Jet = jet;
            Cloud = cloud;
        }

        public double Wind { get; }
        public double Wing { get; }
        public double Jet { get; }
        public double Cloud { get; }
    }
}
