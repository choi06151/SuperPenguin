using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>속도 단계 하나. 비행의 화면 속력이 From을 넘으면 이 모습이 된다.</summary>
    [Serializable]
    public sealed class SpeedTier
    {
        [Tooltip("단계 이름. 처음 도달하면 화면에 크게 보여 준다")]
        public string Name;
        [Tooltip("비행의 화면 속력(유닛/초)이 이 값부터 이 단계다")]
        public float From;
        [Tooltip("번갈아 보여 일렁이게 하는 그림. 오른쪽으로 나는 모습")]
        public Sprite[] Frames;
        public Color LineColor = Color.white;
        public Color GhostColor = Color.white;
        [Tooltip("이 단계에 오르는 순간의 흔들림(0~1)")]
        public float Shake = 0.3f;
    }
}
