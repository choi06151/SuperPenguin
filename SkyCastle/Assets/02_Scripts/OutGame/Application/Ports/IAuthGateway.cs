using UnityEngine;

namespace SkyCastle.UseCases
{
    public interface IAuthGateway
    {
        /// <summary>이 기기에 지난번 계정이 남아 있어 바로 이어할 수 있는가.</summary>
        bool CanResume { get; }

        /// <summary>남아 있는 계정의 닉네임. 모르면 null.</summary>
        string SavedNickname { get; }

        Awaitable SignupAsync(string loginId, string password, string nickname);
        Awaitable LoginAsync(string loginId, string password);

        /// <summary>아이디·비밀번호·닉네임을 지어서 가입하고 들어간다.</summary>
        Awaitable QuickStartAsync();

        /// <summary>남아 있는 계정으로 들어간다.</summary>
        Awaitable ResumeAsync();

        Awaitable<Account> LoadAccountAsync();

        /// <summary>내 계정을 바꾼다. null인 것은 그대로 둔다.</summary>
        Awaitable<Account> ChangeAccountAsync(string loginId, string password, string nickname);
    }
}
