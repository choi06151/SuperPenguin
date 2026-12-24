namespace SkyCastle.Infrastructure
{
    /// <summary>계정을 만들거나 읽거나 바꾼 결과. 토큰과 비밀번호는 필요할 때만 온다.</summary>
    internal sealed class AccountResponse : Tokens
    {
        public string LoginId { get; set; }
        public string Nickname { get; set; }
        public string Password { get; set; }
    }
}
