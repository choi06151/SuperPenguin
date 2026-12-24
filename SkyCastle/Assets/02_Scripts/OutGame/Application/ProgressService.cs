using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    /// <summary>진행 상황 저장. 저장 요청은 한 번에 하나만 보낸다.</summary>
    public sealed class ProgressService
    {
        private readonly IPlayerRepository _players;
        private readonly GameState _state;
        private bool _busy;
        private bool _queued; // 앞 요청이 끝나기를 기다리는 저장이 있다

        public ProgressService(IPlayerRepository players, GameState state)
        {
            _players = players;
            _state = state;
        }

        public event Action<ServiceException> Failed;
        public event Action Restored;

        /// <summary>지금 상태를 저장한다. 이미 기다리는 저장이 있으면 그 저장이 지금 상태까지 함께 보내므로 새로 만들지 않는다.</summary>
        public async Awaitable<bool> SaveAsync()
        {
            if (_queued)
            {
                return true;
            }

            _queued = true;
            while (_busy)
            {
                await Awaitable.NextFrameAsync();
            }

            _queued = false;
            _busy = true;
            try
            {
                var saved = await _players.SaveAsync(_state.Player.ToSnapshot());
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

        /// <summary>하던 저장이 모두 끝나기를 기다린다.</summary>
        public async Awaitable WaitUntilSavedAsync()
        {
            while (_busy || _queued)
            {
                await Awaitable.NextFrameAsync();
            }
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
                _state.Player.Restore(await _players.LoadAsync());
                Restored?.Invoke();
            }
            catch (ServiceException inner)
            {
                Failed?.Invoke(inner);
            }
        }
    }
}
