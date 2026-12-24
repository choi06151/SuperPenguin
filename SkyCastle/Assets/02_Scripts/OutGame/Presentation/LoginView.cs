using System;
using SkyCastle.UseCases;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>첫 화면. 바로 시작하거나 아이디로 들어간다. 입력 검사와 안내만 담당한다.</summary>
    public sealed class LoginView : MonoBehaviour
    {
        [Tooltip("누르면 계정을 지어서 바로 들어간다. 지난번 계정이 남아 있으면 이어한다")]
        [SerializeField] private Button _quick;
        [SerializeField] private Text _quickLabel;
        [SerializeField] private Text _quickHint;
        [SerializeField] private InputField _loginId;
        [SerializeField] private InputField _password;
        [SerializeField] private InputField _nickname;
        [SerializeField] private Text _status;
        [SerializeField] private Button _login;
        [SerializeField] private Button _signup;

        private Func<LoginRequest, Awaitable> _submit;
        private Func<Awaitable> _quickStart;
        private Action _refreshQuick;

        /// <param name="auth">남아 있는 계정을 알려 준다.</param>
        public void Initialize(Func<LoginRequest, Awaitable> submit, Func<Awaitable> quickStart, IAuthGateway auth)
        {
            _submit = submit;
            _quickStart = quickStart;
            _refreshQuick = () => ShowQuick(auth.CanResume, auth.SavedNickname);
            _refreshQuick();
            _quick.onClick.AddListener(() => Enter(_quickStart));
            _login.onClick.AddListener(() => Submit(false));
            _signup.onClick.AddListener(() => Submit(true));
        }

        private void ShowQuick(bool canResume, string nickname)
        {
            _quickLabel.text = canResume ? "이어하기" : "바로 시작";
            _quickHint.text = !canResume ? "가입 없이 바로! 이름은 알아서 지어 드려요" : nickname != null ? $"{nickname}, 다시 왔네요!" : "지난번 계정으로 이어서 날아요";
        }

        private void Submit(bool signup)
        {
            var request = new LoginRequest(_loginId.text.Trim().ToLowerInvariant(), _password.text, _nickname.text.Trim(), signup);
            var problem = request.Validate();
            if (problem != null)
            {
                _status.text = problem;
                return;
            }

            Enter(() => _submit(request));
        }

        private async void Enter(Func<Awaitable> enter)
        {
            SetInteractable(false);
            _status.text = "서버 접속 중... (처음에는 1분쯤 걸릴 수 있어요)";
            try
            {
                await enter();
            }
            catch (ServiceException exception)
            {
                _status.text = ServiceMessages.Describe(exception);
                _refreshQuick(); // 남아 있던 계정이 풀렸으면 바로 시작으로 바뀐다
                SetInteractable(true);
            }
        }

        private void SetInteractable(bool on) => _quick.interactable = _login.interactable = _signup.interactable = on;
    }
}
