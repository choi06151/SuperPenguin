using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>파츠 id와 트랙에 붙는 그림. 펭귄은 뒤와 앞 사이로 지나간다.</summary>
    [Serializable]
    public sealed class PartArt
    {
        public string Id;
        public Texture2D Back;
        public Texture2D Front;
    }
}
