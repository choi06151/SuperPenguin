using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    /// <summary>저장, 부적, 랭킹. 서버 요청은 한 번에 하나만 보낸다.</summary>
    public sealed class ProgressService
    {
        private readonly Backend _backend;
        private readonly GameState _state;
        private bool _busy;

        public ProgressService(Backend backend, GameState state)
        {
            _backend = backend;
            _state = state;
        }

        public event Action<ServiceException> Failed;
        public event Action Restored;

        public async Awaitable<bool> SaveAsync()
        {
            await LockAsync();
            try
            {
                var saved = await _backend.Players.SaveAsync(_state.Player.ToSnapshot());
                _state.Player.AcknowledgeSave(saved.Version);
                return true;
            }
            catch (ServiceException exception)
            {
                await RecoverAsync(exception);
                return false;
            }
            finally
            {
                _busy = false;
            }
        }

        /// <returns>판정 결과. 요청에 실패하면 null.</returns>
        public async Awaitable<TalismanResult> EnhanceTalismanAsync()
        {
            if (!await SaveAsync())
            {
                return null;
            }

            await LockAsync();
            try
            {
                var moneyAtRequest = _state.Player.Money;
                var result = await _backend.Talisman.EnhanceAsync(_state.Player.Version);
                _state.Player.ApplyTalisman(result.Player, moneyAtRequest);
                return result;
            }
            catch (ServiceException exception)
            {
                await RecoverAsync(exception);
                return null;
            }
            finally
            {
                _busy = false;
            }
        }

        public async Awaitable<Leaderboard> LoadLeaderboardAsync()
        {
            await SaveAsync();
            return await _backend.Leaderboard.LoadLeaderboardAsync();
        }

        private async Awaitable LockAsync()
        {
            while (_busy)
            {
                await Awaitable.NextFrameAsync();
            }

            _busy = true;
        }

        private async Awaitable RecoverAsync(ServiceException exception)
        {
            if (exception.Code != "VERSION_CONFLICT" && exception.Code != "INVALID_PROGRESS")
            {
                Failed?.Invoke(exception);
                return;
            }

            try
            {
                _state.Player.Restore(await _backend.Players.LoadAsync());
                Restored?.Invoke();
            }
            catch (ServiceException inner)
            {
                Failed?.Invoke(inner);
            }
        }
    }
}
