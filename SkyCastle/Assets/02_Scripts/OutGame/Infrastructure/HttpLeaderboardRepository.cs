using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;
using UnityEngine.Networking;

namespace SkyCastle.Infrastructure
{
    public sealed class HttpLeaderboardRepository : ILeaderboardRepository
    {
        private readonly ApiClient _client;

        public HttpLeaderboardRepository(ApiClient client) => _client = client;

        public Awaitable<Leaderboard> LoadLeaderboardAsync() => _client.GetAsync<Leaderboard>("/ranking");

        public Awaitable<PenguinProfile> LoadProfileAsync(string nickname) =>
            _client.GetAsync<PenguinProfile>("/visit?nickname=" + UnityWebRequest.EscapeURL(nickname));
    }
}
