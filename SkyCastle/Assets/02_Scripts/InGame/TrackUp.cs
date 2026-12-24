using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>길에 얹는 그림(띠·파츠)의 위쪽 방향. 완만한 곳은 슬라이드 그림처럼 세로이고, 가파를수록 길에 수직으로 눕는다.</summary>
    public static class TrackUp
    {
        private const float Gentle = 40f; // 이 각도까지는 세로
        private const float Steep = 62f; // 이 각도부터는 길에 수직

        /// <summary>direction은 나아가는 방향. steepLength는 가장 가파를 때의 길이로, 1보다 작으면 띠가 얇아진다.</summary>
        public static Vector2 At(Vector2 direction, float steepLength)
        {
            var angle = Mathf.Abs(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            var normal = new Vector2(-direction.y, direction.x).normalized;
            return Vector2.Lerp(Vector2.up, normal * steepLength, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Gentle, Steep, angle)));
        }
    }
}
