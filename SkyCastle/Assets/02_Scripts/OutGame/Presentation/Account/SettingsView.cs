using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>설정 창과, 홈 화면에서 창을 여는 톱니바퀴 버튼. 닉네임·아이디·비밀번호를 바꾼다.</summary>
    public sealed class SettingsView : MonoBehaviour, ISettingsView
    {
        [SerializeField] private Button _open;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _close;
        [SerializeField] private InputField _nickname;
        [SerializeField] private InputField _loginId;
        [SerializeField] private InputField _password;
        [SerializeField] private Button _save;
        [SerializeField] private Text _status;

        public string Nickname => _nickname.text.Trim();
        public string LoginId => _loginId.text.Trim().ToLowerInvariant();
        public string Password => _password.text;

        public event Action Opened;
        public event Action Closed;
        public event Action SaveRequested;

        private void Awake()
        {
            _open.onClick.AddListener(() =>
            {
                _panel.SetActive(true);
                Opened?.Invoke();
            });
            _close.onClick.AddListener(() =>
            {
                _panel.SetActive(false);
                Closed?.Invoke();
            });
            _save.onClick.AddListener(() => SaveRequested?.Invoke());
        }

        public void ShowAccount(string nickname, string loginId, string password)
        {
            _nickname.text = nickname;
            _loginId.text = loginId;
            _password.text = password;
        }

        public void ShowStatus(string text) => _status.text = text;

        /// <summary>서버를 기다리는 동안에는 고치거나 저장할 수 없다.</summary>
        public void SetEditable(bool isEditable) =>
            _nickname.interactable = _loginId.interactable = _password.interactable = _save.interactable = isEditable;

        /// <summary>날아가거나 놀러 간 동안에는 설정 버튼을 숨긴다.</summary>
        public void SetAway(bool isAway)
        {
            _open.gameObject.SetActive(!isAway);
            if (isAway)
            {
                _panel.SetActive(false);
            }
        }
    }
}
