using System;

namespace SkyCastle.Presentation
{
    /// <summary>닉네임·아이디·비밀번호를 바꾸는 설정 창.</summary>
    public interface ISettingsView
    {
        string Nickname { get; }
        string LoginId { get; }
        string Password { get; }

        event Action Opened;
        event Action Closed;
        event Action SaveRequested;

        void ShowAccount(string nickname, string loginId, string password);

        void ShowStatus(string text);

        /// <summary>서버를 기다리는 동안에는 고치거나 저장할 수 없다.</summary>
        void SetEditable(bool isEditable);

        void SetAway(bool isAway);
    }
}
