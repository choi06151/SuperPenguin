using System;
using System.Runtime.InteropServices;
using SkyCastle.UseCases;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>로그인 화면. 입력 검사와 안내만 담당한다.</summary>
    public sealed class LoginView : MonoBehaviour
    {
        [SerializeField] private InputField _email;
        [SerializeField] private InputField _password;
        [SerializeField] private InputField _nickname;
        [SerializeField] private Text _status;
        [SerializeField] private Button _login;
        [SerializeField] private Button _signup;
        [SerializeField] private Button _offline;

        private Func<LoginRequest, Awaitable> _submit;

        public void Initialize(Func<LoginRequest, Awaitable> submit, Action browseOffline)
        {
            _submit = submit;
            UseBrowserPrompt(_nickname);
            _login.onClick.AddListener(() => Submit(false));
            _signup.onClick.AddListener(() => Submit(true));
            _offline.gameObject.SetActive(Application.isEditor);
            _offline.onClick.AddListener(() => browseOffline());
        }

        private async void Submit(bool signup)
        {
            var request = new LoginRequest(_email.text.Trim(), _password.text, _nickname.text.Trim(), signup);
            var problem = request.Validate();
            if (problem != null)
            {
                _status.text = problem;
                return;
            }

            _login.interactable = _signup.interactable = false;
            _status.text = "서버 접속 중... (처음에는 1분쯤 걸릴 수 있어요)";
            try
            {
                await _submit(request);
            }
            catch (ServiceException exception)
            {
                _status.text = Describe(exception);
                _login.interactable = _signup.interactable = true;
            }
        }

        private static string Describe(ServiceException exception)
        {
            switch (exception.Code)
            {
                case "INVALID_CREDENTIALS":
                    return "이메일 또는 비밀번호가 다릅니다";
                case "EMAIL_TAKEN":
                    return "이미 가입한 이메일입니다";
                case "NICKNAME_TAKEN":
                    return "이미 있는 닉네임입니다";
                default:
                    return exception.Message;
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern string SkyPrompt(string title, string value);

        // Web 빌드의 입력칸은 한글 조합이 안 되므로 브라우저 입력창을 쓴다.
        private static void UseBrowserPrompt(InputField field)
        {
            field.readOnly = true;
            var trigger = field.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => field.text = SkyPrompt("닉네임 (2~12자)", field.text));
            trigger.triggers.Add(click);
        }
#else
        private static void UseBrowserPrompt(InputField field)
        {
        }
#endif
    }
}
