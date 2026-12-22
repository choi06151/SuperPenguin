using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>인게임이 읽는 점프대 모양.</summary>
    public interface IRampShape
    {
        /// <summary>슬라이드 끝에서부터 이어 붙인 조각들.</summary>
        IReadOnlyList<RampStep> RampSteps { get; }
        /// <summary>끝에 pieceId 조각을 하나 더 붙였을 때의 조각들.</summary>
        IReadOnlyList<RampStep> RampStepsWith(string pieceId);
    }
}
