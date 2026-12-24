namespace SkyCastle.Domain
{
    /// <summary>점프대 조각의 모양. 경사 말고는 파츠를 붙일 자리가 없다. 씬에 번호로 저장되므로 새 종류는 맨 뒤에 넣는다.</summary>
    public enum PieceKind
    {
        /// <summary>경사각과 길이만 다른 판.</summary>
        Slope,
        /// <summary>한 바퀴 도는 루프. 속력이 모자라면 떨어진다.</summary>
        Loop,
        /// <summary>끊어진 다리. 속력이 모자라면 못 건너고 떨어진다. 또 이을수록 넓어진다.</summary>
        Gap,
        /// <summary>골짜기. 내려갔다가 둥글게 휘어 가파르게 솟는다. 바닥이 가까우면 얕아진다.</summary>
        Bowl,
        /// <summary>낙타등. 봉우리를 넘을 때마다 몸이 붕 뜬다.</summary>
        Hump,
        /// <summary>큰 루프. 커서 더 빨라야 돌 수 있다.</summary>
        BigLoop,
        /// <summary>회오리. 여러 바퀴를 돌며 내려간다. 내려간 만큼 빨라진다.</summary>
        Twist,
    }
}
