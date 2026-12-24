using System;

namespace SkyCastle.Presentation
{
    /// <summary>첫 화면. 바로 시작하거나 아이디로 들어간다.</summary>
    public interface ILoginView
    {
        string LoginId { get; }
        string Password { get; }
        string Nickname { get; }

        event Action QuickStartRequested;

        /// <summary>아이디로 들어간다. true면 새로 가입한다.</summary>
        event Action<bool> LoginRequested;

        void ShowQuickStart(string label, string hint);

        void ShowStatus(string text);

        void SetInteractable(bool isInteractable);
    }
}
