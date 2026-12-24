namespace SkyCastle.Domain
{
    /// <summary>펀치부터 점프대 끝까지, 길을 타는 속력을 정하는 값.</summary>
    public interface ILaunchStats
    {
        /// <summary>펀치에 맞은 직후 펭귄의 속력(m/s). 펀치 강화가 키운다.</summary>
        double PushSpeed { get; }
        /// <summary>슬라이드를 내려오며 얻는 에너지에 곱하는 값. 슬라이드 높이기가 레벨마다 키운다.</summary>
        double SlidePull { get; }
        /// <summary>발사 속력에 곱하는 값. 밥을 먹어 무거울수록 밀고 나가는 힘이 커진다.</summary>
        double LaunchMultiplier { get; }
        /// <summary>
        /// 점프대 길을 length유닛 가면서 drop유닛만큼 내려오면(-면 올라가면) 속력에 곱하는 값. 가파를수록, 이번 내리막에서 이미 많이 떨어졌을수록(fallen) 크다.
        /// </summary>
        double RampGain(double drop, double length, double fallen);
        /// <summary>360도 루프를 한 번 돌 때 잃는 운동 에너지의 비율(0~1).</summary>
        double LoopLoss { get; }
    }
}
