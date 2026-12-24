using System;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>비행 중에만 보이는 화면: 거리 표지판, 구간 막대, 펭귄 옆에 붙는 보너스.</summary>
    public interface IFlightView
    {
        /// <summary>지금까지의 거리와 지역. notice는 그 아래 한 줄 알림이고 없으면 빈 글자다.</summary>
        void ShowDistance(string distance, string region, string notice);

        /// <summary>구간 막대. 위치는 지역 번호이고 소수점 아래는 그 지역을 지난 비율이다.</summary>
        void ShowGauge(double position, double best, Func<int, int> artOf, string label);

        /// <summary>펭귄 옆에 보너스를 적은 종이를 붙인다.</summary>
        void ShowBonus(string text, Color paper);
    }
}
