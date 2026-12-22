namespace SkyCastle.Domain
{
    /// <summary>파츠가 펭귄이 지나갈 때 하는 일.</summary>
    public enum PartKind
    {
        None,
        /// <summary>그 자리에서 속력이 (1+효과)배가 된다.</summary>
        Speed,
        /// <summary>날아갈 때 위로 뜨는 속력이 더해진다.</summary>
        Spring,
        /// <summary>지나가는 속력만큼 펭귄을 돌린다. 공중에서 돈 바퀴 수만큼 돈을 번다.</summary>
        Spin,
    }
}
