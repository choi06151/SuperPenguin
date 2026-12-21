namespace SkyCastle.Domain
{
    /// <summary>InGame이 읽는 수치. InGame은 재화를 직접 만지지 않는다.</summary>
    public interface IStageStats
    {
        int DropsPerPunch { get; }
        float PunchCooldown { get; }
        double HeadHitRate { get; }
        float HeadScale { get; }
        int PowerLevel { get; }
        int VarietyLevel { get; }
        int HelperLevel(string id);
        HelperDefinition FindHelper(string id);
        DropDefinition RollDrop();
        bool RollHeadHit();
    }
}
