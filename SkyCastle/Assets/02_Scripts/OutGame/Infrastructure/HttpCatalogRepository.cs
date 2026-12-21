using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    public sealed class HttpCatalogRepository : ICatalogRepository
    {
        private readonly ApiClient _client;

        public HttpCatalogRepository(ApiClient client) => _client = client;

        public Awaitable<GameCatalog> LoadCatalogAsync() => _client.GetAsync<GameCatalog>("/gamedata");
    }
}
