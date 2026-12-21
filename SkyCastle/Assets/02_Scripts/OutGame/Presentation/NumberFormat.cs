namespace SkyCastle.Presentation
{
    internal static class NumberFormat
    {
        private static readonly string[] Units = { "", "만", "억", "조", "경" };

        public static string Short(double value)
        {
            var unit = 0;
            while (value >= 10000 && unit < Units.Length - 1)
            {
                value /= 10000;
                unit++;
            }

            var format = unit == 0 || value >= 100 ? "#,0" : "0.#";
            return value.ToString(format) + Units[unit];
        }

        public static string Distance(double meters) =>
            meters < 10000 ? $"{meters:#,0}m" : $"{Short(meters / 1000)}km";
    }
}
