using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.UseCases
{
    public interface ITalismanGateway
    {
        Awaitable<TalismanResult> EnhanceAsync(int version);
    }
}
