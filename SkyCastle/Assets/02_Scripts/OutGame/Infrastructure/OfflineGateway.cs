using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    /// <summary>에디터 둘러보기용. 유저 데이터를 서버에 남기지 않는다.</summary>
    public sealed class OfflineGateway : IAuthGateway, IPlayerRepository, ITalismanGateway, ILeaderboardRepository
    {
        public async Awaitable SignupAsync(string email, string password, string nickname) =>
            await Awaitable.NextFrameAsync();

        public async Awaitable LoginAsync(string email, string password) => await Awaitable.NextFrameAsync();

        public async Awaitable<PlayerSnapshot> LoadAsync()
        {
            await Awaitable.NextFrameAsync();
            return new PlayerSnapshot();
        }

        public async Awaitable<PlayerSnapshot> SaveAsync(PlayerSnapshot snapshot)
        {
            await Awaitable.NextFrameAsync();
            snapshot.Version++;
            return snapshot;
        }

        public async Awaitable<TalismanResult> EnhanceAsync(int version)
        {
            await Awaitable.NextFrameAsync();
            throw new ServiceException("OFFLINE", "둘러보기에서는\n부적을 쓸 수 없어");
        }

        public async Awaitable<Leaderboard> LoadLeaderboardAsync()
        {
            await Awaitable.NextFrameAsync();
            return new Leaderboard();
        }
    }
}
