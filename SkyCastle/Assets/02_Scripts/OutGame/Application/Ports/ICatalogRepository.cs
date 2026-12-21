using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    public interface ICatalogRepository
    {
        Awaitable<GameCatalog> LoadCatalogAsync();
    }
}
