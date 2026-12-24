using System;

namespace SkyCastle.Presentation
{
    /// <summary>큰 수를 우리말 단위로 줄여 적는다. 성장에 끝이 없으므로 이름이 다 떨어지면 자릿수로 적는다.</summary>
    internal static class NumberFormat
    {
        private const double Step = 10000;
        private const double LightYear = 9.4607304725808e15; // m

        // 무량대수(10^68)까지는 실제 단위이고, 그 뒤는 이 게임에서 지어낸 단위다.
        private static readonly string[] Units =
        {
            "", "만", "억", "조", "경", "해", "자", "양", "구", "간", "정", "재", "극",
            "항하사", "아승기", "나유타", "불가사의", "무량대수", "펭", "퐁", "핑", "팡", "뿡",
        };

        public static string Short(double value)
        {
            var small = value;
            var unit = 0;
            while (small >= Step && unit < Units.Length - 1)
            {
                small /= Step;
                unit++;
            }

            if (small >= Step)
            {
                var digits = Math.Floor(Math.Log10(value));
                return $"{value / Math.Pow(10, digits):0.0}e{digits:0}";
            }

            var format = unit == 0 || small >= 100 ? "#,0" : "0.#";
            return small.ToString(format) + Units[unit];
        }

        /// <summary>작은 수는 소수점까지.</summary>
        public static string Decimal(double value) => value < 100 ? value.ToString("0.##") : Short(value);

        public static string Money(double money) => $"{Short(money)}원";

        /// <summary>번 돈이나 돌려받은 돈.</summary>
        public static string Earned(double money) => $"+{Money(money)}";

        public static string Percent(double ratio) => $"+{ratio * 100:0.#}%";

        /// <summary>몇 배가 되었는가. 10배부터는 소수점을 버린다.</summary>
        public static string Times(double ratio) => $"{Decimal(Math.Round(ratio, ratio < 10 ? 2 : 0))}배";

        /// <summary>m로 받아 m, km, 광년 중 알맞은 단위로 적는다.</summary>
        public static string Distance(double meters) =>
            meters < 10000 ? $"{meters:#,0}m"
            : meters < LightYear ? $"{Short(meters / 1000)}km"
            : $"{(meters < LightYear * 100 ? (meters / LightYear).ToString("0.#") : Short(meters / LightYear))}광년";

        /// <summary>지갑 옆에 적는 최고 거리.</summary>
        public static string Best(double meters) => $"최고 {Distance(meters)}";
    }
}
