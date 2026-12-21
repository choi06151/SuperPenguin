using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    /// <summary>로그인 후 게임 상태를 불러온다.</summary>
    public sealed class SessionService
    {
        private readonly Backend _backend;

        public SessionService(Backend backend) => _backend = backend;

        public async Awaitable<GameState> StartAsync(string email, string password, string nickname, bool signup)
        {
            if (signup)
            {
                await _backend.Auth.SignupAsync(email, password, nickname);
            }
            else
            {
                await _backend.Auth.LoginAsync(email, password);
            }

            var catalog = await _backend.Catalog.LoadCatalogAsync();
            var snapshot = await _backend.Players.LoadAsync();
            return new GameState(new Player(snapshot), catalog);
        }
    }
}
