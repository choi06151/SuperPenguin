namespace SkyCastle.Shared
{
    public static class NumberFormat
    {
        /// <summary>12,345 → 1.23만</summary>
        public static string Short(long value)
        {
            if (value < 10_000)
            {
                return value.ToString("N0");
            }

            if (value < 100_000_000)
            {
                return (value / 1e4).ToString("0.##") + "만";
            }

            if (value < 1_000_000_000_000)
            {
                return (value / 1e8).ToString("0.##") + "억";
            }

            if (value < 10_000_000_000_000_000)
            {
                return (value / 1e12).ToString("0.##") + "조";
            }

            return (value / 1e16).ToString("0.##") + "경";
        }
    }
}
