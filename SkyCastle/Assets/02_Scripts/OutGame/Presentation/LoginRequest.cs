namespace SkyCastle.Presentation
{
    public readonly struct LoginRequest
    {
        public LoginRequest(string email, string password, string nickname, bool signup)
        {
            Email = email;
            Password = password;
            Nickname = nickname;
            Signup = signup;
        }

        public string Email { get; }
        public string Password { get; }
        public string Nickname { get; }
        public bool Signup { get; }

        /// <returns>문제가 없으면 null.</returns>
        public string Validate()
        {
            if (!Email.Contains("@") || Password.Length < 6)
            {
                return "이메일과 6자 이상 비밀번호를 입력하세요";
            }

            if (Signup && (Nickname.Length < 2 || Nickname.Length > 12))
            {
                return "닉네임은 2~12자입니다";
            }

            return null;
        }
    }
}
