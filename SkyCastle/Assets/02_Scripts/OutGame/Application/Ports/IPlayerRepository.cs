using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    public interface IPlayerRepository
    {
        Awaitable<PlayerSnapshot> LoadAsync();
        Awaitable<PlayerSnapshot> SaveAsync(PlayerSnapshot snapshot);
    }
}
