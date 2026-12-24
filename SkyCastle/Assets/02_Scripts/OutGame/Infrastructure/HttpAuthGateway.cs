using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    public sealed class HttpAuthGateway : IAuthGateway
    {
        private readonly ApiClient _client;
        private readonly SavedSession _saved;

        public HttpAuthGateway(ApiClient client, SavedSession saved)
        {
            _client = client;
            _saved = saved;
        }

        public bool CanResume => _saved.RefreshToken != null;
        public string SavedNickname => _saved.Nickname;

        public async Awaitable SignupAsync(string loginId, string password, string nickname)
        {
            await _client.AuthenticateAsync<Tokens>("/auth/signup", new { loginId, password, nickname });
            _saved.KeepAccount(loginId, nickname, null);
        }

        public async Awaitable LoginAsync(string loginId, string password)
        {
            await _client.AuthenticateAsync<Tokens>("/auth/login", new { loginId, password });
            if (loginId != _saved.LoginId)
            {
                _saved.KeepAccount(loginId, null, null);
            }
        }

        public async Awaitable QuickStartAsync()
        {
            var made = await _client.AuthenticateAsync<AccountResponse>("/auth/quick", new { });
            _saved.KeepAccount(made.LoginId, made.Nickname, made.Password);
        }

        public async Awaitable ResumeAsync()
        {
            try
            {
                await _client.ResumeAsync(_saved.RefreshToken);
            }
            catch (ServiceException exception) when (exception.Code == "UNAUTHORIZED")
            {
                await LoginAgainAsync();
            }
        }

        public async Awaitable<Account> LoadAccountAsync() => Keep(await _client.GetAsync<AccountResponse>("/auth/account"), _saved.Password);

        public async Awaitable<Account> ChangeAccountAsync(string loginId, string password, string nickname)
        {
            var changed = await _client.PutAsync<AccountResponse>("/auth/account", new { loginId, password, nickname });
            if (password != null)
            {
                _client.Adopt(changed); // 비밀번호를 바꾸면 예전 토큰은 끊긴다
            }

            return Keep(changed, password == null ? _saved.Password : null);
        }

        /// <summary>토큰이 끊겼을 때, 지어 준 비밀번호를 알고 있으면 그것으로 다시 들어간다.</summary>
        private async Awaitable LoginAgainAsync()
        {
            try
            {
                if (_saved.Password != null)
                {
                    await LoginAsync(_saved.LoginId, _saved.Password);
                    return;
                }
            }
            catch (ServiceException exception) when (exception.Code == "INVALID_CREDENTIALS")
            {
                // 다른 기기에서 비밀번호를 바꿨다. 아래에서 알린다.
            }

            _saved.Clear();
            throw new ServiceException("SESSION_LOST", "로그인이 풀렸어요. 아이디로 다시 로그인해 주세요");
        }

        private Account Keep(AccountResponse account, string password)
        {
            _saved.KeepAccount(account.LoginId, account.Nickname, password);
            return new Account(account.LoginId, account.Nickname, password);
        }
    }
}
