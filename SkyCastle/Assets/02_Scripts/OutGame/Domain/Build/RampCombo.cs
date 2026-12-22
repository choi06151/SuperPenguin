namespace SkyCastle.Domain
{
    /// <summary>바로 앞 조각과 이어져 생기는 콤보. 그 조각의 장점이 커진다.</summary>
    public enum RampCombo
    {
        None,
        /// <summary>내리막 바로 뒤의 오르막.</summary>
        SkiJump,
        /// <summary>오르막 바로 뒤의 내리막.</summary>
        Coaster,
    }
}
