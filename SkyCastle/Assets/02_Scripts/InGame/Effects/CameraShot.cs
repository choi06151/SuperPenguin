using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>한 장면의 구도.</summary>
    [Serializable]
    public struct CameraShot
    {
        [Tooltip("1보다 크면 멀리서, 작으면 가까이서 본다")]
        public float Zoom;
        [Tooltip("0이면 화면 가운데를 그대로 두고, 1이면 펭귄을 가운데에 놓는다")]
        [Range(0, 1)] public float Follow;
        [Tooltip("이 구도로 옮겨 가는 부드러움(초). 작을수록 확 바뀐다")]
        public float Seconds;
        [Tooltip("이 구도로 머무는 시간(초). 순간 장면에만 쓴다")]
        public float Hold;
        [Tooltip("펭귄을 화면 가운데보다 이만큼 아래에 둔다(화면 높이의 절반이 1). 위에 영수증이 뜨는 착지에 쓴다")]
        [Range(0, 1)] public float Drop;

        public CameraShot(float zoom, float follow, float seconds, float hold = 0, float drop = 0)
        {
            Zoom = zoom;
            Follow = follow;
            Seconds = seconds;
            Hold = hold;
            Drop = drop;
        }

        /// <summary>두 구도의 사이.</summary>
        public static CameraShot Lerp(CameraShot from, CameraShot to, float t) => new CameraShot(
            Mathf.Lerp(from.Zoom, to.Zoom, t), Mathf.Lerp(from.Follow, to.Follow, t), Mathf.Lerp(from.Seconds, to.Seconds, t),
            drop: Mathf.Lerp(from.Drop, to.Drop, t));
    }
}
