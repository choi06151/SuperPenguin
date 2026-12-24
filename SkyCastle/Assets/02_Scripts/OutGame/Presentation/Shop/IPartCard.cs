namespace SkyCastle.Presentation
{
    /// <summary>끌어다 놓는 카드(파츠, 점프대 조각).</summary>
    public interface IPartCard : IItemCard
    {
        /// <summary>isAffordable이 false면 회색으로 보인다. 붙인 조각의 모양을 바꾸는 것은 무료라 회색이어도 끌 수 있다.</summary>
        void Show(string title, string effect, string cost, bool isAffordable);

        /// <summary>그림을 경사각만큼 눕힌다.</summary>
        void SetIconAngle(float angle);
    }
}
