using SkyCastle.Domain;

namespace SkyCastle.Bootstrap
{
    /// <summary>한 펭귄의 무대를 움직이는 규칙 묶음. 내 무대와 놀러 간 무대가 하나씩 가진다.</summary>
    internal sealed class StageRules
    {
        public StageRules(GameState state)
        {
            Items = new ItemBook(state);
            Parts = new PartService(state, Items);
            Ramp = new RampService(state, Items);
            Flight = new FlightRules(state, Parts);
        }

        public ItemBook Items { get; }
        public PartService Parts { get; }
        public RampService Ramp { get; }
        public FlightRules Flight { get; }
    }
}
