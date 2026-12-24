namespace SkyCastle.Domain
{
    /// <summary>공중에서 작용하는 힘.</summary>
    public interface IFlightStats
    {
        /// <summary>count번 날갯짓한 뒤의 다음 날갯짓 한 번의 힘. 원래 비행 속력에 대한 비율이고, 할수록 지쳐서 약해진다.</summary>
        double FlapPower(int count);
        /// <summary>날아가는 동안 작용하는 힘(날개·순풍·제트 팩).</summary>
        FlightPhysics Physics { get; }
    }
}
