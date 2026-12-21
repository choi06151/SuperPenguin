using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>연장 단계 하나의 그림과 펭귄이 지나가는 선.</summary>
    [Serializable]
    public sealed class SlidePath
    {
        public Sprite Back;
        public Sprite Front;
        public Vector2[] Points;
    }
}
