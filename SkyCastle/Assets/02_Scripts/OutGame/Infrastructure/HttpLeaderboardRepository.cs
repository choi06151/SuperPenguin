using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    public sealed class HttpLeaderboardRepository : ILeaderboardRepository
    {
        private readonly ApiClient _client;

        public HttpLeaderboardRepository(ApiClient client) => _client = client;

        public Awaitable<Leaderboard> LoadLeaderboardAsync() => _client.GetAsync<Leaderboard>("/ranking");
    }
}
