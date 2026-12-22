using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>인게임이 읽는 게임 상태.</summary>
    public interface IStageStats
    {
        /// <summary>펀치에 맞은 직후 펭귄의 속력(m/s). 펀치 강화가 키운다.</summary>
        double PushSpeed { get; }
        /// <summary>슬라이드 끝에서 튀어나갈 때 더해지는 속력(m/s). 구름 도약대.</summary>
        double LaunchBoost { get; }
        /// <summary>발사 속력에 곱하는 값. 밥을 먹어 무거울수록 밀고 나가는 힘이 커진다.</summary>
        double LaunchMultiplier { get; }
        /// <summary>count번 날갯짓한 뒤의 다음 날갯짓 한 번의 힘. 원래 비행 속력에 대한 비율이고, 할수록 지쳐서 약해진다.</summary>
        double FlapPower(int count);
        /// <summary>날아가는 동안 작용하는 힘(날개·순풍·제트 팩).</summary>
        FlightPhysics Physics { get; }
        /// <summary>360도 루프를 한 번 돌 때 잃는 운동 에너지의 비율(0~1).</summary>
        double LoopLoss { get; }
        int UpgradeLevel(string id);
        PartKind PartKindOf(string partId);
        /// <summary>파츠의 세기. 뜻은 PartKind마다 다르다. Spin은 지나가는 속력 1m/s당 초당 바퀴 수.</summary>
        double PartEffect(string partId);
        /// <summary>해당 높이(m)가 속한 높이 구간 번호. 0부터. 배경이 이 번호로 바뀐다.</summary>
        int HeightZoneIndex(double height);
        /// <summary>해당 거리(m)가 속한 지역 번호. 0부터. 땅과 기물이 이 번호로 바뀐다.</summary>
        int DistanceZoneIndex(double distance);
        /// <summary>해당 높이(m)에서 만날 수 있는 것들.</summary>
        IReadOnlyList<SkyObject> SkyObjectsAt(double height);
    }
}
