using SkyCastle.Domain;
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
            var quick = BackendFactory.Quick();
            _ = new LoginPresenter(_view, quick.Auth, LoginAsync, () => QuickStartAsync(quick));
        }

        private static async Awaitable LoginAsync(LoginRequest request)
        {
            var backend = BackendFactory.Online();
            var session = new SessionService(backend);
            Enter(backend, request.Signup
                ? await session.SignupAsync(request.LoginId, request.Password, request.Nickname)
                : await session.LoginAsync(request.LoginId, request.Password), false);
        }

        private static async Awaitable QuickStartAsync(Backend backend)
        {
            var isNew = !backend.Auth.CanResume;
            Enter(backend, await new SessionService(backend).QuickStartAsync(), isNew);
        }

        private static void Enter(Backend backend, GameState state, bool isNamedForMe)
        {
            SessionContext.Set(backend, state, isNamedForMe);
            SceneManager.LoadScene(GameBootstrapper.SceneName);
        }
    }
}
