using UnityEngine;

namespace SkyCastle.Infrastructure
{
    /// <summary>
    /// 다음에 바로 이어할 수 있게 이 기기에 남기는 계정.
    /// 비밀번호는 빠른 시작이 지어 준 것만 남긴다. 직접 정한 비밀번호는 남기지 않고 갱신 토큰으로 이어한다.
    /// </summary>
    public sealed class SavedSession
    {
        private const string TokenKey = "session_token";
        private const string LoginIdKey = "session_login_id";
        private const string PasswordKey = "session_password";
        private const string NicknameKey = "session_nickname";

        public string RefreshToken => Read(TokenKey);
        public string LoginId => Read(LoginIdKey);
        public string Password => Read(PasswordKey);
        public string Nickname => Read(NicknameKey);

        public void KeepToken(string refreshToken) => Write(TokenKey, refreshToken);

        public void KeepAccount(string loginId, string nickname, string password)
        {
            Write(LoginIdKey, loginId);
            Write(NicknameKey, nickname);
            Write(PasswordKey, password);
        }

        public void Clear()
        {
            KeepToken(null);
            KeepAccount(null, null, null);
        }

        private static string Read(string key)
        {
            var value = PlayerPrefs.GetString(key, "");
            return value == "" ? null : value;
        }

        private static void Write(string key, string value)
        {
            PlayerPrefs.SetString(key, value ?? "");
            PlayerPrefs.Save(); // 웹에서는 저장을 불러야 창을 닫아도 남는다
        }
    }
}
