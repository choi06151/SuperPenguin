using SkyCastle.UseCases;

namespace SkyCastle.Presentation
{
    /// <summary>서버 오류를 화면에 적을 말로 바꾼다.</summary>
    internal static class ServiceMessages
    {
        public static string Describe(ServiceException exception)
        {
            switch (exception.Code)
            {
                case "INVALID_CREDENTIALS":
                    return "아이디 또는 비밀번호가 다릅니다";
                case "ID_TAKEN":
                    return "이미 있는 아이디입니다";
                case "NICKNAME_TAKEN":
                    return "이미 있는 닉네임입니다";
                default:
                    return exception.Message;
            }
        }
    }
}
