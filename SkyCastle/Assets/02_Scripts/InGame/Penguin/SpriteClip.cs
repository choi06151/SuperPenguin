using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    [Serializable]
    public sealed class SpriteClip
    {
        public string Name;
        public Sprite[] Frames;
        public float Fps = 10;
        /// <summary>발(바닥)이 부모 원점에 오도록 옮기는 값.</summary>
        public Vector2 Offset;
        /// <summary>그림을 돌리는 각도(도). 엎드린 그림을 나는 방향에 맞출 때 쓴다.</summary>
        public float Angle;
    }
}
