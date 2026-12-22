using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    public sealed class HttpPlayerRepository : IPlayerRepository
    {
        private readonly ApiClient _client;

        public HttpPlayerRepository(ApiClient client) => _client = client;

        public Awaitable<PlayerSnapshot> LoadAsync() => _client.GetAsync<PlayerSnapshot>("/player");

        public Awaitable<PlayerSnapshot> SaveAsync(PlayerSnapshot snapshot) =>
            _client.PutAsync<PlayerSnapshot>("/player", new
            {
                snapshot.Version,
                snapshot.Money,
                snapshot.Intel,
                Height = snapshot.BestHeight,
                snapshot.Upgrades,
                snapshot.Helpers,
            });
    }
}
