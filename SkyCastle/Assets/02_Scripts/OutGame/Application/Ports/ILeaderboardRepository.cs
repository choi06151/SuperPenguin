using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    public interface ILeaderboardRepository
    {
        Awaitable<Leaderboard> LoadLeaderboardAsync();
    }
}
