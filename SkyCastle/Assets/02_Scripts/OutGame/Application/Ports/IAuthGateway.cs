using UnityEngine;

namespace SkyCastle.UseCases
{
    public interface IAuthGateway
    {
        Awaitable SignupAsync(string email, string password, string nickname);
        Awaitable LoginAsync(string email, string password);
    }
}
