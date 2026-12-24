using System.Linq;

namespace SkyCastle.UseCases
{
    /// <summary>아이디·비밀번호·닉네임의 형식. 서버의 검사와 같다. 문제가 없으면 null을 돌려준다.</summary>
    public static class AccountRules
    {
        public static string CheckLoginId(string text)
        {
            var isEmail = text.Contains("@");
            var isPlain = text.Length >= 4 && text.Length <= 20 && text.All(x => IsAsciiLetter(x) || IsDigit(x) || x == '_');
            return isEmail || isPlain ? null : "아이디는 영어와 숫자로 4~20자입니다";
        }

        public static string CheckPassword(string text) =>
            text.Length >= 6 && text.Length <= 72 ? null : "비밀번호는 6자 이상입니다";

        public static string CheckNickname(string text)
        {
            if (text.Length < 2 || text.Length > 12)
            {
                return "닉네임은 2~12자입니다";
            }

            return text.All(x => IsAsciiLetter(x) || IsDigit(x) || IsKorean(x) || x == '_' || x == ' ')
                ? null : "닉네임은 한글, 영어, 숫자로 지어 주세요";
        }

        private static bool IsAsciiLetter(char x) => (x >= 'a' && x <= 'z') || (x >= 'A' && x <= 'Z');

        private static bool IsDigit(char x) => x >= '0' && x <= '9';

        private static bool IsKorean(char x) => (x >= '가' && x <= '힣') || (x >= 'ㄱ' && x <= 'ㅣ');
    }
}
