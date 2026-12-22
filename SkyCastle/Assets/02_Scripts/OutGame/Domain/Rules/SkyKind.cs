namespace SkyCastle.Domain
{
    /// <summary>하늘에서 만난 것에 부딪히면 일어나는 일.</summary>
    public enum SkyKind
    {
        /// <summary>위로 떠오른다.</summary>
        Up,
        /// <summary>앞으로 밀려 나간다.</summary>
        Forward,
        /// <summary>기본 돈의 일부를 더 번다.</summary>
        Money,
        /// <summary>느려진다. 피해야 한다.</summary>
        Bad,
    }
}
