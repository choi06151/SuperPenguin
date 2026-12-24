using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>높이 구간 하나의 배경물과 화면에서의 자리.</summary>
    [Serializable]
    public sealed class ZoneArt
    {
        public Sprite Sprite;
        public Vector2 Position;
        public float Scale = 1;
    }
}
