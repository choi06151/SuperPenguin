using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    /// <summary>계정으로 들어가서 게임 상태를 불러온다.</summary>
    public sealed class SessionService
    {
        private readonly Backend _backend;

        public SessionService(Backend backend) => _backend = backend;

        public async Awaitable<GameState> SignupAsync(string loginId, string password, string nickname)
        {
            await _backend.Auth.SignupAsync(loginId, password, nickname);
            return await LoadAsync();
        }

        public async Awaitable<GameState> LoginAsync(string loginId, string password)
        {
            await _backend.Auth.LoginAsync(loginId, password);
            return await LoadAsync();
        }

        /// <summary>남아 있는 계정이 있으면 이어하고, 없으면 새로 지어서 들어간다.</summary>
        public async Awaitable<GameState> QuickStartAsync()
        {
            if (_backend.Auth.CanResume)
            {
                await _backend.Auth.ResumeAsync();
            }
            else
            {
                await _backend.Auth.QuickStartAsync();
            }

            return await LoadAsync();
        }

        /// <summary>기획 데이터와 저장된 진행 상황을 읽는다.</summary>
        public async Awaitable<GameState> LoadAsync()
        {
            var catalog = await _backend.Catalog.LoadCatalogAsync();
            var snapshot = await _backend.Players.LoadAsync();
            return new GameState(new Player(snapshot), catalog);
        }
    }
}
