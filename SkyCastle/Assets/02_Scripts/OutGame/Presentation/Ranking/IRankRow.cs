namespace SkyCastle.Presentation
{
    /// <summary>순위표의 한 줄.</summary>
    public interface IRankRow
    {
        void Show(int rank, string nickname, string title, string record, bool isFirst, bool isMine);

        void Hide();
    }
}
