namespace SkyCastle.Domain
{
    /// <summary>붙인 파츠의 종류와 세기.</summary>
    public interface IPartStats
    {
        PartKind PartKindOf(string partId);
        /// <summary>그 자리에 붙은 파츠의 세기(레벨·확성기 포함). 뜻은 PartKind마다 다르다. Spin은 지나가는 속력 1m/s당 초당 바퀴 수.</summary>
        double PartEffect(PartSlot slot);
    }
}
