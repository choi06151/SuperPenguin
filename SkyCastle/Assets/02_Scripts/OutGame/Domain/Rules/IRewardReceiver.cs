namespace SkyCastle.Domain
{
    /// <summary>InGame에서 일어난 획득을 받는다. 반환값은 배수를 적용한 실제 획득량.</summary>
    public interface IRewardReceiver
    {
        long EarnIntel(double baseAmount);
        long EarnMoney(double baseAmount);
        void SetBuff(double multiplier);
    }
}
