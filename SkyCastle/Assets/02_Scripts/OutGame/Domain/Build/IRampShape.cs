using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>인게임이 읽는 점프대 모양.</summary>
    public interface IRampShape
    {
        /// <summary>슬라이드 끝에서부터 이어 붙인 조각들.</summary>
        IReadOnlyList<RampStep> RampSteps { get; }
        /// <summary>at번째 조각을 pieceId로 바꿨을 때의 조각들. at이 조각 수와 같으면 끝에 하나 더 붙인다.</summary>
        IReadOnlyList<RampStep> RampStepsWith(string pieceId, int at);
    }
}
