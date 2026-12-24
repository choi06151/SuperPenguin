using System;
using SkyCastle.Domain;

namespace SkyCastle.Presentation
{
    /// <summary>점프대와 비행에서 일어난 일을 부르는 말. 상점, 비행 화면, 영수증이 함께 쓴다.</summary>
    internal static class FlightTexts
    {
        public const double Tired = 0.8; // 점프대에서 속력이 이보다 느려지면 알려 준다

        /// <summary>속력이 모자라 떨어지는 자리.</summary>
        public static string FallPlace(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.Gap:
                    return "다리";
                case PieceKind.BigLoop:
                    return "큰 루프";
                case PieceKind.Twist:
                    return "회오리";
                default:
                    return "루프";
            }
        }

        /// <summary>특별한 조각을 무사히 지났을 때 띄우는 말과 소리의 높이.</summary>
        public static (string Name, float Pitch) BonusOf(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.BigLoop:
                    return ("<size=60>초대형 360도 회전 보너스!!</size>", 0.8f);
                case PieceKind.Twist:
                    return ("빙글빙글 회오리 보너스!", 1.4f);
                case PieceKind.Hump:
                    return ("낙타등 점프 보너스!", 1.6f);
                case PieceKind.Gap:
                    return ("다리 건너기 보너스!", 1.2f);
                default:
                    return ("360도 회전 보너스!", 1);
            }
        }

        /// <summary>돈 바퀴 수. 셀 수 있을 때만 숫자로 적고, 너무 많으면 얼마나 어지러운지로 말한다.</summary>
        public static string Spin(double turns) =>
            turns < 100 ? $"{Math.Floor(turns):0}바퀴 회전" : turns < 1e4 ? "빙글빙글 회전" : turns < 1e7 ? "어질어질 회전" : "별이 보이는 회전";
    }
}
