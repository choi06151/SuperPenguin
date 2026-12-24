using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>첫 화면. 바로 시작하거나 아이디로 들어간다.</summary>
    public sealed class LoginView : MonoBehaviour, ILoginView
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

        public string LoginId => _loginId.text.Trim().ToLowerInvariant();
        public string Password => _password.text;
        public string Nickname => _nickname.text.Trim();

        public event Action QuickStartRequested;
        public event Action<bool> LoginRequested;

        private void Awake()
        {
            _quick.onClick.AddListener(() => QuickStartRequested?.Invoke());
            _login.onClick.AddListener(() => LoginRequested?.Invoke(false));
            _signup.onClick.AddListener(() => LoginRequested?.Invoke(true));
        }

        public void ShowQuickStart(string label, string hint)
        {
            _quickLabel.text = label;
            _quickHint.text = hint;
        }

        public void ShowStatus(string text) => _status.text = text;

        public void SetInteractable(bool isInteractable) =>
            _quick.interactable = _login.interactable = _signup.interactable = isInteractable;
    }
}
