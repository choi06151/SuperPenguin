using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>거리 구간(지역) 하나의 땅과 기물 그림.</summary>
    [Serializable]
    public sealed class RegionArt
    {
        public Sprite Ground;
        public Sprite Landmark;
        [Tooltip("결과에 나오는 기물 이름")]
        public string LandmarkName;
        [Tooltip("펭귄이 꽂히는 높이(기물 아래 끝에서부터 유닛)")]
        public float HitHeight = 1.5f;
        [Tooltip("땅에 꽂힐 때 튀는 조각의 색")]
        public Color Splash = Color.white;
    }
}
