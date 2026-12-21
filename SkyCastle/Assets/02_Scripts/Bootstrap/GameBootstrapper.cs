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
        [SerializeField] private BuildBoard _board;
        [SerializeField] private RampView _ramp;

        [Tooltip("개발용. 시작할 때 보유 돈이 이 값보다 적으면 이 값까지 채운다. 0이면 끈다. 에디터·개발 빌드에서만 적용.")]
        [SerializeField] private long _devStartMoney = 100000;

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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (state.Player.Money < _devStartMoney)
            {
                state.Player.EarnMoney(_devStartMoney - state.Player.Money);
            }
#endif
            var rules = new FlightRules(state);
            var build = new BuildService(state);
            var presenter = new GamePresenter(_view, state, rules, new ShopService(state), build,
                new ProgressService(backend, state));

            _director.Initialize(rules, rules, build);
            _director.Progressed += presenter.ShowDistance;
            _director.Finished += async result =>
            {
                await presenter.ShowResultAsync(result);
                _director.ResetStage(); // 펭귄을 출발대로 되돌리고 다음 발사를 기다린다
                presenter.ShowReady();
                presenter.ShowEndingIfEscaped(result);
            };
            _view.Bind(async () =>
            {
                presenter.ShowFlying();
                await _director.LaunchAsync();
            }, id =>
            {
                presenter.Buy(id);
                _director.ResetStage();
            }, presenter.SelectCategory);
            presenter.BuildModeChanged += _board.Show;
            presenter.LayoutChanged += () => _board.Draw(state.Player.Layout);
            _board.Draw(state.Player.Layout);
            presenter.ShapeModeChanged += editing =>
            {
                _director.SetEditView(editing);
                _ramp.HidePreview();
            };
            presenter.RampChanged += _director.RefreshRamp;
            _view.PartDragged += (id, position) =>
            {
                if (build.IsPiece(id))
                {
                    if (_view.IsOverBoard(position) && !build.IsRampFull)
                    {
                        _ramp.ShowPreview((float)build.Find(id).EffectPerLevel);
                    }
                    else
                    {
                        _ramp.HidePreview();
                    }

                    return;
                }

                if (_board.TryGetCell(position, out var cell))
                {
                    _board.Hover(cell, build.CanPlace(id, cell));
                }
                else
                {
                    _board.HideCursor();
                }
            };
            _view.PartDropped += (id, position) =>
            {
                _board.HideCursor();
                _ramp.HidePreview();
                if (build.IsPiece(id))
                {
                    if (_view.IsOverBoard(position))
                    {
                        presenter.AddPiece(id);
                    }

                    return;
                }

                if (_board.TryGetCell(position, out var cell))
                {
                    presenter.PlacePart(id, cell);
                }
            };
            _view.BoardClicked += position =>
            {
                if (presenter.IsShapeMode)
                {
                    presenter.RemoveLastPiece();
                    return;
                }

                if (_board.TryGetCell(position, out var cell))
                {
                    presenter.RemovePart(cell);
                }
            };
            _view.SetFlying(false);
            _view.ShowMessage("발사를 눌러 펭귄을 보내자!");
            presenter.Refresh();
        }
    }
}
