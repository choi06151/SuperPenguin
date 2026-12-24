using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>날갯짓 연습 레벨이 Level 이상이면 보이는 장비.</summary>
    [Serializable]
    public struct OutfitItem
    {
        public int Level;
        public GameObject Object;
    }
}
