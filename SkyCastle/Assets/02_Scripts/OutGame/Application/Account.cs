namespace SkyCastle.UseCases
{
    /// <summary>내 계정. 비밀번호는 빠른 시작이 지어 준 것을 아직 바꾸지 않았을 때만 알 수 있다.</summary>
    public sealed class Account
    {
        public Account(string loginId, string nickname, string password)
        {
            LoginId = loginId;
            Nickname = nickname;
            Password = password;
        }

        public string LoginId { get; }
        public string Nickname { get; }
        /// <summary>모르면 null.</summary>
        public string Password { get; }
    }
}
