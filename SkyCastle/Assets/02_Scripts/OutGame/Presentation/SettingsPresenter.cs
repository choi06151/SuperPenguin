using System;
using SkyCastle.UseCases;

namespace SkyCastle.Presentation
{
    /// <summary>설정 창에서 내 계정을 보여 주고 바꾼다.</summary>
    public sealed class SettingsPresenter
    {
        private const string KnownNote = "다른 기기에서는 이 아이디와 비밀번호로 로그인하세요";
        private const string SecretNote = "비밀번호는 바꿀 때만 적으세요";

        private readonly SettingsView _view;
        private readonly GameView _game;
        private readonly IAuthGateway _auth;
        private Account _account;
        private bool _busy;

        public SettingsPresenter(SettingsView view, GameView game, IAuthGateway auth)
        {
            _view = view;
            _game = game;
            _auth = auth;
            _view.Opened += Open;
            _view.Closed += () => _game.PlaySound(_game.TapSound);
            _view.SaveRequested += Save;
        }

        /// <summary>닉네임이 바뀌었다. 순위표에 적힌 이름도 바뀐다.</summary>
        public event Action NicknameChanged;

        private void Open()
        {
            _game.PlaySound(_game.TapSound);
            if (_busy)
            {
                return;
            }

            Run("불러오는 중...", async () => Show(await _auth.LoadAccountAsync(), null));
        }

        private void Save()
        {
            _game.PlaySound(_game.TapSound);
            if (_busy || _account == null)
            {
                return;
            }

            var nickname = Changed(_view.Nickname, _account.Nickname);
            var loginId = Changed(_view.LoginId, _account.LoginId);
            var password = Changed(_view.Password, _account.Password ?? "");
            if (nickname == null && loginId == null && password == null)
            {
                _view.ShowStatus("바뀐 것이 없어요");
                return;
            }

            var problem = (nickname == null ? null : AccountRules.CheckNickname(nickname))
                ?? (loginId == null ? null : AccountRules.CheckLoginId(loginId))
                ?? (password == null ? null : AccountRules.CheckPassword(password));
            if (problem != null)
            {
                _view.ShowStatus(problem);
                return;
            }

            Run("저장하는 중...", async () =>
            {
                Show(await _auth.ChangeAccountAsync(loginId, password, nickname), "바꿨어요!");
                _game.PlaySound(_game.UpgradeSound);
                if (nickname != null)
                {
                    NicknameChanged?.Invoke();
                }
            });
        }

        private async void Run(string status, Func<UnityEngine.Awaitable> work)
        {
            _busy = true;
            _view.SetEditable(false);
            _view.ShowStatus(status);
            try
            {
                await work();
            }
            catch (ServiceException exception)
            {
                _game.PlaySound(_game.DenySound);
                _view.ShowStatus(ServiceMessages.Describe(exception));
            }
            finally
            {
                _busy = false;
                _view.SetEditable(_account != null);
            }
        }

        private void Show(Account account, string status)
        {
            _account = account;
            _view.ShowAccount(account.Nickname, account.LoginId, account.Password ?? "");
            _view.ShowStatus(status ?? (account.Password != null ? KnownNote : SecretNote));
        }

        /// <returns>그대로면 null.</returns>
        private static string Changed(string now, string before) => now == before ? null : now;
    }
}
