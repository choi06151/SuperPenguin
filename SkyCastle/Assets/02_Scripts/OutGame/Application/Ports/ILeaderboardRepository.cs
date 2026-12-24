using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    public interface ILeaderboardRepository
    {
        Awaitable<Leaderboard> LoadLeaderboardAsync();

        /// <summary>그 별명을 쓰는 펭귄의 슬라이드·점프대·차림을 읽는다.</summary>
        Awaitable<PenguinProfile> LoadProfileAsync(string nickname);
    }
}
