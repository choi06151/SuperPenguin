using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    public sealed class HttpTalismanGateway : ITalismanGateway
    {
        private readonly ApiClient _client;

        public HttpTalismanGateway(ApiClient client) => _client = client;

        public async Awaitable<TalismanResult> EnhanceAsync(int version)
        {
            var response = await _client.PostAsync<Response>("/player/talisman", new { version });
            return new TalismanResult { Success = response.Success, Player = response };
        }

        private sealed class Response : PlayerSnapshotResponse
        {
            public bool Success { get; set; }
        }
    }
}
