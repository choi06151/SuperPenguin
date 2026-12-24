using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>인게임이 읽는 세상의 지도: 높이와 거리에 따라 무엇이 보이고 무엇을 만나는가.</summary>
    public interface IWorldMap
    {
        /// <summary>해당 높이(m)가 속한 높이 구간 번호. 0부터. 배경이 이 번호로 바뀐다.</summary>
        int HeightZoneIndex(double height);
        /// <summary>해당 거리(m)가 속한 지역 번호. 0부터. 땅과 기물이 이 번호로 바뀐다.</summary>
        int DistanceZoneIndex(double distance);
        /// <summary>그 높이 구간에 쓰는 배경 그림 번호. 구간은 끝없이 이어지지만 그림은 되풀이한다.</summary>
        int HeightZoneArt(int zone);
        /// <summary>그 지역에 쓰는 땅·기물 그림 번호.</summary>
        int DistanceZoneArt(int zone);
        /// <summary>해당 높이(m)에서 만날 수 있는 것들.</summary>
        IReadOnlyList<SkyObject> SkyObjectsAt(double height);
    }
}
