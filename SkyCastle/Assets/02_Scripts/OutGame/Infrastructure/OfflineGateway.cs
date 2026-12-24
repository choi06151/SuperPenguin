using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    /// <summary>에디터에서 서버 없이 플레이할 때 쓴다. 계정과 진행 상황은 플레이를 멈추면 사라진다.</summary>
    public sealed class OfflineGateway : IAuthGateway, IPlayerRepository
    {
        private Account _account;

        public OfflineGateway() =>
            _account = new Account($"penguin_{Random.Range(100000, 1000000)}", $"연습펭귄{Random.Range(1, 10000)}", $"pw{Random.Range(100000, 1000000)}");

        /// <summary>마지막으로 저장한 진행 상황. 아직 저장한 적이 없으면 null이다.</summary>
        public PlayerSnapshot Saved { get; private set; }

        public string Nickname => _account.Nickname;
        public bool CanResume => false;
        public string SavedNickname => null;

        public async Awaitable SignupAsync(string loginId, string password, string nickname) =>
            await ChangeAccountAsync(loginId, password, nickname);

        public async Awaitable LoginAsync(string loginId, string password) => await Awaitable.NextFrameAsync();

        public async Awaitable QuickStartAsync() => await Awaitable.NextFrameAsync();

        public async Awaitable ResumeAsync() => await Awaitable.NextFrameAsync();

        public async Awaitable<Account> LoadAccountAsync()
        {
            await Awaitable.NextFrameAsync();
            return _account;
        }

        public async Awaitable<Account> ChangeAccountAsync(string loginId, string password, string nickname)
        {
            await Awaitable.NextFrameAsync();
            _account = new Account(loginId ?? _account.LoginId, nickname ?? _account.Nickname, password == null ? _account.Password : null);
            return _account;
        }

        public async Awaitable<PlayerSnapshot> LoadAsync()
        {
            await Awaitable.NextFrameAsync();
            return new PlayerSnapshot();
        }

        public async Awaitable<PlayerSnapshot> SaveAsync(PlayerSnapshot snapshot)
        {
            await Awaitable.NextFrameAsync();
            snapshot.Version++;
            Saved = snapshot;
            return snapshot;
        }
    }
}
