using System;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>첫 화면에서 적은 것을 검사하고 게임에 들어간다. 들어가지 못하면 까닭을 알려 준다.</summary>
    public sealed class LoginPresenter
    {
        private readonly ILoginView _view;
        private readonly ISoundPlayer _sounds;
        private readonly IAuthGateway _quickAuth;
        private readonly Func<LoginRequest, Awaitable> _login;
        private readonly Func<Awaitable> _quickStart;

        /// <param name="quickAuth">바로 시작 버튼이 쓰는 곳. 남아 있는 계정을 알려 준다.</param>
        /// <param name="login">아이디로 들어간다.</param>
        /// <param name="quickStart">가입 없이 바로 들어간다.</param>
        public LoginPresenter(ILoginView view, ISoundPlayer sounds, IAuthGateway quickAuth, Func<LoginRequest, Awaitable> login,
            Func<Awaitable> quickStart)
        {
            _view = view;
            _sounds = sounds;
            _quickAuth = quickAuth;
            _login = login;
            _quickStart = quickStart;
            _view.QuickStartRequested += () => Enter(_quickStart);
            _view.LoginRequested += Login;
            ShowQuickStart();
        }

        private void ShowQuickStart()
        {
            if (!_quickAuth.CanResume)
            {
                _view.ShowQuickStart("바로 시작", "가입 없이 바로! 이름은 알아서 지어 드려요");
                return;
            }

            _view.ShowQuickStart("이어하기",
                _quickAuth.SavedNickname != null ? $"{_quickAuth.SavedNickname}, 다시 왔네요!" : "지난번 계정으로 이어서 날아요");
        }

        private void Login(bool isSignup)
        {
            var request = new LoginRequest(_view.LoginId, _view.Password, _view.Nickname, isSignup);
            var problem = request.Validate();
            if (problem != null)
            {
                _sounds.Play(SoundId.Deny);
                _view.ShowStatus(problem);
                return;
            }

            Enter(() => _login(request));
        }

        private async void Enter(Func<Awaitable> enter)
        {
            _sounds.Play(SoundId.Tap);
            _view.SetInteractable(false);
            _view.ShowStatus("서버 접속 중... (처음에는 1분쯤 걸릴 수 있어요)");
            try
            {
                await enter();
            }
            catch (ServiceException exception)
            {
                _sounds.Play(SoundId.Deny);
                _view.ShowStatus(ServiceMessages.Describe(exception));
                ShowQuickStart(); // 남아 있던 계정이 풀렸으면 바로 시작으로 바뀐다
                _view.SetInteractable(true);
            }
        }
    }
}
