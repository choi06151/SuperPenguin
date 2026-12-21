using SkyCastle.Presentation;
using SkyCastle.UseCases;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyCastle.Bootstrap
{
    /// <summary>로그인 씬의 조립 지점.</summary>
    public sealed class LoginBootstrapper : MonoBehaviour
    {
        public const string SceneName = "Login";

        [SerializeField] private LoginView _view;

        private void Start()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            _view.Initialize(
                request => EnterAsync(BackendFactory.Online(), request),
                async () => await EnterAsync(BackendFactory.Offline(), default));
        }

        private static async Awaitable EnterAsync(Backend backend, LoginRequest request)
        {
            var state = await new SessionService(backend)
                .StartAsync(request.Email, request.Password, request.Nickname, request.Signup);
            SessionContext.Set(backend, state);
            SceneManager.LoadScene(GameBootstrapper.SceneName);
        }
    }
}
