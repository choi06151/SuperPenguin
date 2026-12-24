using System;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>점프대 조각의 크기(유닛).</summary>
    [Serializable]
    public sealed class RampShape
    {
        [Tooltip("경사 조각 하나의 길이. 급상승 하나와 급강하 하나면 언덕이 된다")]
        public float PieceLength = 3.2f;
        [Tooltip("특별한 조각의 앞뒤에 붙는 평평한 길(앞뒤를 합친 길이)")]
        public float SpecialLength = 1.3f;
        [Tooltip("조각이 만나는 곳을 둥글리는 길이(양쪽 각각). 조각 길이의 절반을 넘지 않는다")]
        public float BendLength = 0.9f;
        [Tooltip("360도 루프의 반지름. 클수록 돌 때 더 빨라야 한다")]
        public float LoopRadius = 1.5f;
        [Tooltip("루프를 도는 동안 앞으로 나가는 거리. 들어가는 길과 나오는 길이 겹치지 않게 한다")]
        public float LoopDrift = 1.4f;
        [Tooltip("첫 끊어진 다리의 너비. 두 번째는 2배, 세 번째는 3배로 넓어진다")]
        public float GapLength = 1.6f;
        [Tooltip("골짜기로 내려가는 각과 솟는 각(도), 바닥을 둥글리는 반지름, 앞뒤 비탈을 합친 길이")]
        public float BowlAngle = 68f;
        public float BowlExitAngle = 46f;
        public float BowlRadius = 2.1f;
        public float BowlLength = 2.6f;
        [Tooltip("낙타등 봉우리 하나의 너비와 높이")]
        public float HumpWidth = 2.3f;
        public float HumpHeight = 0.75f;
        [Tooltip("큰 루프의 앞뒤 길을 합친 길이(앞 조각과 겹치지 않게 길다), 반지름, 도는 동안 앞으로 나가는 거리")]
        public float BigLoopLength = 4.6f;
        public float BigLoopRadius = 2.7f;
        public float BigLoopDrift = 1.8f;
        [Tooltip("회오리의 반지름, 한 바퀴에 앞으로 나가는 거리와 내려가는 거리")]
        public float TwistRadius = 1.15f;
        public float TwistDrift = 1.9f;
        public float TwistSink = 1.5f;
        [Tooltip("펭귄이 지나는 선이 슬라이드의 가장 낮은 곳보다 이만큼 위까지만 내려간다. 그 밑은 땅이다")]
        public float FloorMargin = 0f;
    }
}
