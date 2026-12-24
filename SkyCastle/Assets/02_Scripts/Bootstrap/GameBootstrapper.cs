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
        [SerializeField] private RankingView _rankingView;
        [SerializeField] private SuperLook _superLook;
        [SerializeField] private StagePokes _pokes;
        [SerializeField] private VisitView _visitView;
        [SerializeField] private SettingsView _settingsView;

        [Tooltip("개발용. 시작할 때 보유 돈이 이 값보다 적으면 이 값까지 채운다. 0이면 끈다. 에디터·개발 빌드에서만 적용.")]
        [SerializeField] private double _devStartMoney = 100000;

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
                    state = await new SessionService(backend).LoadAsync();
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
            var progress = new ProgressService(backend, state);
            var presenter = new GamePresenter(_view, state, rules, new ShopService(state), build, progress);
            var ranking = new RankingPresenter(_rankingView, _view, state, rules, progress);
            ranking.FirstChanged += _superLook.Show;
            var settings = new SettingsPresenter(_settingsView, _view, backend.Auth);
            settings.NicknameChanged += async () => await ranking.RefreshAsync();
            void SetAway(bool away)
            {
                ranking.SetAway(away);
                _settingsView.SetAway(away);
            }

            _director.Initialize(rules, rules, build);
            _director.Progressed += presenter.ShowProgress;
            _director.PartPassed += presenter.ShowPartPassed;
            _director.SpanFinished += presenter.ShowSpan;
            _director.Dropped += presenter.ShowDropped;
            _director.AirborneChanged += _view.SetFlapping;
            _director.SkyHit += presenter.ShowSkyHit;
            _effects.TierReached += presenter.ShowSpeedTier;
            presenter.Forecast = () => _director.Forecast();
            presenter.ForecastPiece = (pieceId, at) => _director.Forecast(pieceId, at);
            presenter.ForecastWith = stats => _director.Forecast(stats);
            _director.Boosted += presenter.ShowBoost;
            _director.Flapped += presenter.ShowFlap;
            _view.FlapRequested += _director.Flap;
            _director.Finished += async result =>
            {
                if (result.IsBest)
                {
                    _effects.Celebrate();
                }

                await presenter.ShowResultAsync(result);
                _director.ResetStage(); // 펭귄을 출발대로 되돌리고 다음 발사를 기다린다
                if (result.IsBest)
                {
                    _director.Cheer();
                }

                presenter.ShowReady();
                SetAway(false);
                if (result.IsBest)
                {
                    await ranking.RefreshAsync();
                }
            };
            _view.Bind(async () =>
            {
                presenter.ShowFlying();
                SetAway(true);
                await _director.LaunchAsync();
            }, (id, charge) =>
            {
                var before = _director.Forecast();
                var levels = presenter.Buy(id, charge);
                if (levels == 0)
                {
                    return;
                }

                _director.ResetStage();
                _board.Refresh(); // 슬라이드 높이가 바뀌면 파츠도 새 길에 맞춘다
                presenter.ShowUpgraded(id, levels, before, _director.Forecast());
            }, presenter.ShowCharging, presenter.SelectCategory);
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
            var visit = new VisitPresenter(_visitView, _view, ranking, state, progress);
            visit.Arrived += (visited, isFirst) =>
            {
                presenter.ShowAway();
                SetAway(true);
                _director.Visit(new FlightRules(visited), new BuildService(visited));
                _board.Draw(visited.Player.Layout);
                _superLook.Show(isFirst);
            };
            visit.Left += () =>
            {
                _director.Return(rules, build);
                _board.Draw(state.Player.Layout);
                _superLook.Show(ranking.IsMeFirst);
                presenter.ShowReady();
                SetAway(false);
            };
            const int None = -1;
            var previewing = None; // 끌고 있는 조각이 놓일 자리
            _view.PartDragged += (id, position) =>
            {
                if (build.IsPiece(id))
                {
                    var at = _view.IsOverBoard(position) ? _ramp.PieceAt(position) : None;
                    if (at == previewing)
                    {
                        return; // 예상 기록 계산은 놓일 자리가 바뀔 때 한 번씩만 한다
                    }

                    previewing = at;
                    if (at == None)
                    {
                        _ramp.HidePreview();
                        presenter.HidePiecePreview();
                        return;
                    }

                    _ramp.ShowPreview(build.RampStepsWith(id, at), at);
                    presenter.ShowPiecePreview(id, at);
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
                previewing = None;
                if (build.IsPiece(id))
                {
                    if (_view.IsOverBoard(position))
                    {
                        presenter.PlacePiece(id, _ramp.PieceAt(position));
                    }
                    else
                    {
                        presenter.HidePiecePreview();
                    }

                    return;
                }

                if (_board.TryGetSlot(position, out var slot))
                {
                    presenter.PlacePart(id, slot);
                }
                else
                {
                    presenter.ShowMissedSlot();
                }
            };
            _view.PartTapped += id =>
            {
                if (build.IsPiece(id))
                {
                    presenter.PlacePiece(id, build.Ramp.Pieces.Count); // 톡 누르면 끝에 바로 붙는다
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
                else
                {
                    _pokes.Poke(position);
                }
            };
            _view.StageClicked += _pokes.Poke;
            _view.SetFlying(false);
            _view.ShowMessage(SessionContext.IsNamedForMe
                ? $"반가워요, {(await backend.Auth.LoadAccountAsync()).Nickname}!\n이름은 설정에서 바꿀 수 있어요"
                : "발사를 눌러 펭귄을 보내자!");
            presenter.Refresh();
            await ranking.WatchAsync(destroyCancellationToken);
        }
    }
}
