using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    /// <summary>순위와 다른 펭귄의 모습을 읽는다.</summary>
    public sealed class RankingService
    {
        private readonly ILeaderboardRepository _leaderboard;
        private readonly ProgressService _progress;

        public RankingService(ILeaderboardRepository leaderboard, ProgressService progress)
        {
            _leaderboard = leaderboard;
            _progress = progress;
        }

        /// <summary>방금 세운 기록이 순위에 들어가도록 하던 저장을 끝내고 읽는다.</summary>
        public async Awaitable<Leaderboard> LoadLeaderboardAsync()
        {
            await _progress.WaitUntilSavedAsync();
            return await _leaderboard.LoadLeaderboardAsync();
        }

        /// <summary>놀러 갈 펭귄의 모습을 읽는다.</summary>
        public Awaitable<PenguinProfile> LoadProfileAsync(string nickname) => _leaderboard.LoadProfileAsync(nickname);
    }
}
