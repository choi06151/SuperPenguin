using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>인게임이 읽는 점프대 모양.</summary>
    public interface IRampShape
    {
        /// <summary>슬라이드 끝에서부터 이어 붙인 조각들의 경사각(도). 위쪽이 +.</summary>
        IReadOnlyList<float> RampAngles { get; }
    }
}
