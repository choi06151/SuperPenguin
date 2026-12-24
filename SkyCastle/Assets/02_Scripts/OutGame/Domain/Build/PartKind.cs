namespace SkyCastle.Domain
{
    public enum PartKind
    {
        None,
        /// <summary>가속 고리: 지나는 순간 속력이 커진다.</summary>
        Speed,
        /// <summary>스프링: 발사할 때 위로 뜨는 힘이 커진다.</summary>
        Spring,
        /// <summary>회전 문: 지나는 속력만큼 돌아 돈을 번다.</summary>
        Spin,
        /// <summary>자석: 하늘의 좋은 것이 끌려온다.</summary>
        Magnet,
        /// <summary>풍선: 날아가는 동안 천천히 떨어진다.</summary>
        Balloon,
        /// <summary>확성기: 바로 앞뒤 자리에 붙은 파츠가 세진다.</summary>
        Booster,
        /// <summary>구름 도약대: 땅에 닿는 순간 한 번 더 튕겨 오른다.</summary>
        Cloud,
        /// <summary>얼음 터널: 내리막에 붙이면 빨라진다. 가파를수록 세다.</summary>
        Tunnel,
        /// <summary>대포: 오르막에 붙이면 쏘아 올린다. 가파를수록 세다.</summary>
        Cannon,
    }
}
