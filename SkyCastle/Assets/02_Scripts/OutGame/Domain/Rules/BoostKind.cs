namespace SkyCastle.Domain
{
    /// <summary>비행 중에 거리를 늘려 준 것.</summary>
    public enum BoostKind
    {
        /// <summary>순풍 타기: 뒤에서 바람이 민다.</summary>
        Wind,
        /// <summary>날개 달기: 떨어질 때 활공한다.</summary>
        Wing,
        /// <summary>제트 팩: 떨어지려는 순간 다시 솟구친다.</summary>
        Jet,
        /// <summary>구름 도약대 파츠: 땅에 닿는 순간 한 번 더 튕긴다.</summary>
        Cloud,
    }
}
