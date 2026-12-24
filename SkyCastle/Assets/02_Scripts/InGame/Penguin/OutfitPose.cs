using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>펭귄 그림 한 장에서 장비가 붙는 자리. x·y는 그림 중심 기준 위치, z는 각도(도).</summary>
    [Serializable]
    public struct OutfitPose
    {
        public Sprite Frame;
        public Vector3 Head;
        public Vector3 Neck;
        public Vector3 Torso;
    }
}
