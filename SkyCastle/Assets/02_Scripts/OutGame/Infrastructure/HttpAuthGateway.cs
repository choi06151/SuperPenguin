using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Infrastructure
{
    public sealed class HttpAuthGateway : IAuthGateway
    {
        private readonly ApiClient _client;

        public HttpAuthGateway(ApiClient client) => _client = client;

        public Awaitable SignupAsync(string email, string password, string nickname) =>
            _client.AuthenticateAsync("/auth/signup", new { email, password, nickname });

        public Awaitable LoginAsync(string email, string password) =>
            _client.AuthenticateAsync("/auth/login", new { email, password });
    }
}
