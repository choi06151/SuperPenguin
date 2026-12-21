using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    /// <summary>서버 시간 기준의 수능 일정.</summary>
    public sealed class ExamService
    {
        private readonly ICatalogRepository _repository;
        private readonly GameState _state;
        private DateTimeOffset _serverNow;
        private float _syncedAt;

        public ExamService(ICatalogRepository repository, GameState state)
        {
            _repository = repository;
            _state = state;
            Synchronize();
        }

        public TimeSpan TimeLeft => _state.Catalog.ExamAt - _serverNow.AddSeconds(Time.realtimeSinceStartup - _syncedAt);
        public bool IsOver => TimeLeft <= TimeSpan.Zero;

        public async Awaitable RefreshAsync()
        {
            _state.Catalog = await _repository.LoadCatalogAsync();
            Synchronize();
        }

        private void Synchronize()
        {
            _serverNow = _state.Catalog.ServerNow;
            _syncedAt = Time.realtimeSinceStartup;
        }
    }
}
