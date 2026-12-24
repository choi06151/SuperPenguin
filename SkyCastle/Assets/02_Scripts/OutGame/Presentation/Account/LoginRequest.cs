using SkyCastle.UseCases;

namespace SkyCastle.Presentation
{
    public readonly struct LoginRequest
    {
        public LoginRequest(string loginId, string password, string nickname, bool signup)
        {
            LoginId = loginId;
            Password = password;
            Nickname = nickname;
            Signup = signup;
        }

        public string LoginId { get; }
        public string Password { get; }
        public string Nickname { get; }
        public bool Signup { get; }

        /// <returns>문제가 없으면 null.</returns>
        public string Validate() => AccountRules.CheckLoginId(LoginId) ?? AccountRules.CheckPassword(Password)
            ?? (Signup ? AccountRules.CheckNickname(Nickname) : null);
    }
}
