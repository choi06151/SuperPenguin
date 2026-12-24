namespace SkyCastle.Presentation
{
    /// <summary>홈 화면에서만 열 수 있는 메뉴(순위표, 설정).</summary>
    public interface IHomeMenu
    {
        /// <summary>날아가거나 놀러 간 동안에는 버튼을 숨기고 열려 있던 창을 닫는다.</summary>
        void SetAway(bool isAway);
    }
}
