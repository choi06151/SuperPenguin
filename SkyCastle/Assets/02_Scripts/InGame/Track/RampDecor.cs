using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>특별한 조각에 덧그리는 그림. 펭귄은 뒤와 앞 사이로 지나간다.</summary>
    [Serializable]
    public sealed class RampDecor
    {
        public PieceKind Kind;
        public Sprite Back;
        public Sprite Front;
        [Tooltip("양쪽 끝에 하나씩 그리고 기울이지 않는다(끊어진 다리의 부서진 단면). 아니면 가운데에 하나를 길 방향으로 그린다")]
        public bool OnEdges;
    }
}
