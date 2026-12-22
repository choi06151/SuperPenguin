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
        [SerializeField] private StageEffects _effects;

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
                // 데이터가 오기 전에는 버튼이 동작하지 않으므로 숨기고 불러오는 중임을 알린다.
                _view.SetFlying(true);
                _view.ShowMessage("불러오는 중...\n서버가 깨어나는 데 1분쯤 걸릴 수 있어요");
                try
                {
                    state = await new SessionService(backend).StartAsync(null, null, null, false);
                }
                catch (ServiceException exception)
                {
                    if (this != null)
                    {
                        _view.ShowMessage($"불러오지 못했어요\n{exception.Message}");
                    }

                    return;
                }

                if (this == null)
                {
                    return; // 기획 데이터를 받는 동안 플레이를 멈췄다
                }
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
            _director.Progressed += presenter.ShowProgress;
            _director.PartPassed += presenter.ShowPartPassed;
            _director.LoopFinished += presenter.ShowLoop;
            _director.AirborneChanged += _view.SetFlapping;
            _director.SkyHit += presenter.ShowSkyHit;
            presenter.Forecast = _director.Forecast;
            _director.Flapped += presenter.ShowFlap;
            _view.FlapRequested += _director.Flap;
            _director.Finished += async result =>
            {
                if (result.IsBestDistance || result.IsBestHeight)
                {
                    _effects.Celebrate();
                }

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
                _board.Refresh(); // 슬라이드 높이가 바뀌면 파츠도 새 길에 맞춘다
            }, presenter.SelectCategory);
            presenter.BuildModeChanged += _board.Show;
            presenter.LayoutChanged += () => _board.Draw(state.Player.Layout);
            _board.Draw(state.Player.Layout);
            presenter.ShapeModeChanged += editing =>
            {
                _director.SetEditView(editing);
                _ramp.HidePreview();
            };
            presenter.RampChanged += () =>
            {
                _director.RefreshRamp();
                _board.Refresh();
            };
            _view.PanRequested += _director.PanEditView;
            var previewing = false;
            _view.PartDragged += (id, position) =>
            {
                if (build.IsPiece(id))
                {
                    var over = _view.IsOverBoard(position);
                    if (over == previewing)
                    {
                        return; // 예상 기록 계산은 들어오고 나갈 때 한 번씩만 한다
                    }

                    previewing = over;
                    if (over)
                    {
                        _ramp.ShowPreview((float)build.Find(id).EffectPerLevel);
                        presenter.ShowPiecePreview(id);
                    }
                    else
                    {
                        _ramp.HidePreview();
                        presenter.HidePiecePreview();
                    }

                    return;
                }

                if (_board.TryGetSlot(position, out var slot))
                {
                    _board.ShowPreview(id, slot, build.CanPlace(id, slot));
                }
                else
                {
                    _board.HidePreview();
                }
            };
            _view.PartDropped += (id, position) =>
            {
                _board.HidePreview();
                _ramp.HidePreview();
                previewing = false;
                if (build.IsPiece(id))
                {
                    if (_view.IsOverBoard(position))
                    {
                        presenter.AddPiece(id);
                    }

                    return;
                }

                if (_board.TryGetSlot(position, out var slot))
                {
                    presenter.PlacePart(id, slot);
                }
            };
            _view.BoardClicked += position =>
            {
                if (presenter.IsShapeMode)
                {
                    presenter.RemoveLastPiece();
                    return;
                }

                if (_board.TryGetSlot(position, out var slot))
                {
                    presenter.RemovePart(slot);
                }
            };
            _view.SetFlying(false);
            _view.ShowMessage("발사를 눌러 펭귄을 보내자!");
            presenter.Refresh();
        }
    }
}
