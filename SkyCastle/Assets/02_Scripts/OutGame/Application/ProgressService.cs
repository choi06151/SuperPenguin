using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    /// <summary>저장과 랭킹 조회. 서버 요청은 한 번에 하나만 보낸다.</summary>
    public sealed class ProgressService
    {
        private readonly Backend _backend;
        private readonly GameState _state;
        private bool _busy;
        private bool _queued; // 앞 요청이 끝나기를 기다리는 저장이 있다

        public ProgressService(Backend backend, GameState state)
        {
            _backend = backend;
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

        /// <summary>방금 세운 기록이 순위에 들어가도록 하던 저장을 끝내고 읽는다.</summary>
        public async Awaitable<Leaderboard> LoadLeaderboardAsync()
        {
            while (_busy || _queued)
            {
                await Awaitable.NextFrameAsync();
            }

            return await _backend.Leaderboard.LoadLeaderboardAsync();
        }

        /// <summary>놀러 갈 펭귄의 모습을 읽는다.</summary>
        public Awaitable<PenguinProfile> LoadProfileAsync(string nickname) => _backend.Leaderboard.LoadProfileAsync(nickname);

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
