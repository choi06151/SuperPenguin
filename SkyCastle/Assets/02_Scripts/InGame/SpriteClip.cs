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
    }
}
