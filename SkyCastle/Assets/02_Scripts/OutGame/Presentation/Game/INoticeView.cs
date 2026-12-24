namespace SkyCastle.Presentation
{
    /// <summary>플레이어에게 무언가를 알리는 자리.</summary>
    public interface INoticeView
    {
        /// <summary>화면 가운데 안내글. 빈 글자면 지운다.</summary>
        void ShowMessage(string message);

        /// <summary>위에서 내려왔다가 사라지는 띠. 새 구간에 들어섰을 때 등.</summary>
        void ShowBanner(string text);

        /// <summary>새 칭호를 상장으로 알린다.</summary>
        void ShowAward(string title, string reason);

        /// <summary>거리 1등이 되었다.</summary>
        void ShowFirstPlace();
    }
}
