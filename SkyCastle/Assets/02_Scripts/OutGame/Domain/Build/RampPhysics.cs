using System;

namespace SkyCastle.Domain
{
    /// <summary>점프대 끝에서 튀어나간 펭귄이 날아가는 거리(수평 도달 거리)를 구하는 물리.</summary>
    public static class RampPhysics
    {
        private const double MinHeight = 0.1;

        /// <summary>속력 speed, 각도 angleDegrees(위쪽이 +)로 지면보다 height 높은 곳에서 던졌을 때 수평 도달 거리.</summary>
        public static double Range(double speed, double angleDegrees, double height, double gravity)
        {
            var angle = angleDegrees * Math.PI / 180;
            var vx = speed * Math.Cos(angle);
            var vy = speed * Math.Sin(angle);
            var air = (vy + Math.Sqrt(vy * vy + 2 * gravity * Math.Max(MinHeight, height))) / gravity;
            return Math.Max(0, vx) * air;
        }

        /// <summary>조각을 붙인 뒤 도달 거리가 붙이기 전의 몇 배인가. 너무 극단적인 값은 잘라 낸다.</summary>
        public static double Ratio(double beforeSpeed, double beforeAngle, double beforeHeight,
            double afterSpeed, double afterAngle, double afterHeight, double gravity)
        {
            var before = Range(beforeSpeed, beforeAngle, beforeHeight, gravity);
            if (before <= 0)
            {
                return 1;
            }

            return Math.Clamp(Range(afterSpeed, afterAngle, afterHeight, gravity) / before, 0.2, 6);
        }
    }
}
