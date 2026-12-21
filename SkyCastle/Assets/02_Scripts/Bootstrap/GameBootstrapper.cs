using SkyCastle.Domain;
using SkyCastle.InGame;
using SkyCastle.Presentation;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Bootstrap
{
    /// <summary>게임 씬의 조립 지점.</summary>
    public sealed class GameBootstrapper : MonoBehaviour
    {
        public const string SceneName = "Game";

        [SerializeField] private FlightDirector _director;
        [SerializeField] private GameView _view;

        private async void Start()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            var backend = SessionContext.Backend;
            var state = SessionContext.State;
            if (state == null)
            {
                // 에디터에서 Game 씬을 바로 실행하면 저장 없는 둘러보기로 시작한다.
                backend = BackendFactory.Offline();
                state = await new SessionService(backend).StartAsync(null, null, null, false);
            }

            var rules = new FlightRules(state);
            var presenter = new GamePresenter(_view, state, rules, new ShopService(state),
                new ProgressService(backend, state));

            _director.Initialize(rules, rules);
            _director.Progressed += presenter.ShowDistance;
            _director.Finished += presenter.ShowResult;
            _view.Bind(async () =>
            {
                presenter.ShowFlying();
                await _director.LaunchAsync();
            }, id =>
            {
                presenter.Buy(id);
                _director.ResetStage();
            });
            _view.SetFlying(false);
            _view.ShowMessage("발사를 눌러 펭귄을 보내자!");
            presenter.Refresh();
        }
    }
}
