using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>인게임이 읽는 게임 상태.</summary>
    public interface IStageStats
    {
        /// <summary>펀치에 맞은 직후 펭귄의 속력(m/s). 펀치 강화가 키운다.</summary>
        double PushSpeed { get; }
        /// <summary>슬라이드를 내려오며 얻는 에너지에 곱하는 값. 슬라이드 높이기가 레벨마다 키운다.</summary>
        double SlidePull { get; }
        /// <summary>발사 속력에 곱하는 값. 밥을 먹어 무거울수록 밀고 나가는 힘이 커진다.</summary>
        double LaunchMultiplier { get; }
        /// <summary>count번 날갯짓한 뒤의 다음 날갯짓 한 번의 힘. 원래 비행 속력에 대한 비율이고, 할수록 지쳐서 약해진다.</summary>
        double FlapPower(int count);
        /// <summary>날아가는 동안 작용하는 힘(날개·순풍·제트 팩).</summary>
        FlightPhysics Physics { get; }
        /// <summary>
        /// 점프대 길을 length유닛 가면서 drop유닛만큼 내려오면(-면 올라가면) 속력에 곱하는 값. 가파를수록, 이번 내리막에서 이미 많이 떨어졌을수록(fallen) 크다.
        /// </summary>
        double RampGain(double drop, double length, double fallen);
        /// <summary>360도 루프를 한 번 돌 때 잃는 운동 에너지의 비율(0~1).</summary>
        double LoopLoss { get; }
        int UpgradeLevel(string id);
        PartKind PartKindOf(string partId);
        /// <summary>그 자리에 붙은 파츠의 세기(레벨·확성기 포함). 뜻은 PartKind마다 다르다. Spin은 지나가는 속력 1m/s당 초당 바퀴 수.</summary>
        double PartEffect(PartSlot slot);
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
