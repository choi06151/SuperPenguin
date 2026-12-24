using SkyCastle.Domain;
using SkyCastle.InGame;
using SkyCastle.Presentation;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Bootstrap
{
    /// <summary>게임 씬의 조립 지점. 객체를 만들어 잇기만 하고, 흐름은 GameFlow·VisitFlow·BoardInput이 맡는다.</summary>
    public sealed class GameBootstrapper : MonoBehaviour
    {
        public const string SceneName = "Game";

        [Header("무대")]
        [SerializeField] private FlightDirector _director;
        [SerializeField] private BuildBoard _board;
        [SerializeField] private RampView _ramp;
        [SerializeField] private StageEffects _effects;
        [SerializeField] private SuperLook _superLook;
        [SerializeField] private StagePokes _pokes;
        [Header("화면")]
        [SerializeField] private GameView _view;
        [SerializeField] private ShopView _shopView;
        [SerializeField] private FlightView _flightView;
        [SerializeField] private WalletView _walletView;
        [SerializeField] private RankingView _rankingView;
        [SerializeField] private VisitView _visitView;
        [SerializeField] private SettingsView _settingsView;
        [SerializeField] private SoundBoard _sounds;

        [Tooltip("개발용. 시작할 때 보유 돈이 이 값보다 적으면 이 값까지 채운다. 0이면 끈다. 에디터·개발 빌드에서만 적용.")]
        [SerializeField] private double _devStartMoney = 100000;

        private async void Start()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            _effects.ContinueMusic(SessionContext.MusicTime);
            var backend = SessionContext.Backend;
            var state = SessionContext.State;
            if (state == null)
            {
                // 에디터에서 Game 씬을 바로 실행하면 저장 없는 둘러보기로 시작한다.
                backend = BackendFactory.Offline();
                state = await LoadStateAsync(backend);
                if (state == null)
                {
                    return;
                }
            }

            FillDevMoney(state);
            var rules = new StageRules(state);
            var world = new WorldMap(state);
            var progress = new ProgressService(backend.Players, state);
            var rankingService = new RankingService(backend.Leaderboard, progress);
            _director.Initialize(rules.Flight, rules.Ramp, world, new RewardRules(state, rules.Flight));
            _board.Draw(rules.Parts.Layout);

            var news = new NewItems(state, rules.Items);
            var tools = new ShopTools(_shopView, _view, _sounds, rules.Items, news, _director.Forecaster);
            var upgrades = new UpgradeShop(tools, state, rules.Flight, new ShopService(state, rules.Items));
            var parts = new PartShop(tools, rules.Parts);
            var ramp = new RampShop(tools, rules.Ramp);
            var shop = new ShopPresenter(_shopView, _walletView, _view, _sounds, state, news, progress, new ShopSection[] { upgrades, parts, ramp });
            var flight = new FlightPresenter(_flightView, _view, _sounds, state, world, rules.Ramp);
            var result = new ResultPresenter(_view, _walletView, _sounds, state, rules.Ramp, world, progress);
            var ranking = new RankingPresenter(_rankingView, _view, _sounds, state, world, rankingService);
            var settings = new SettingsPresenter(_settingsView, _sounds, backend.Auth);
            var visit = new VisitPresenter(_visitView, _view, _sounds, ranking, state, rankingService);
            ranking.FirstChanged += _superLook.Show;
            settings.NicknameChanged += async () => await ranking.RefreshAsync();

            ConnectFlight(flight);
            ConnectShop(upgrades, parts, ramp, rules);
            _view.PanRequested += _director.PanEditView;
            _view.StageClicked += _pokes.Poke;
            _ = new BoardInput(_shopView, _board, _ramp, _pokes, rules, parts, ramp);
            var game = new GameFlow(_director, _effects, _view, shop, flight, result, ranking, new IHomeMenu[] { ranking, settings });
            _ = new VisitFlow(_director, _board, _superLook, game, ranking, visit, rules);

            _view.SetFlying(false);
            shop.Begin(SessionContext.IsNamedForMe
                ? $"반가워요, {(await backend.Auth.LoadAccountAsync()).Nickname}!\n이름은 설정에서 바꿀 수 있어요"
                : null);
            await ranking.WatchAsync(destroyCancellationToken);
        }

        /// <returns>불러오지 못했거나, 기다리는 동안 플레이를 멈췄으면 null.</returns>
        private async Awaitable<GameState> LoadStateAsync(Backend backend)
        {
            // 데이터가 오기 전에는 버튼이 동작하지 않으므로 숨기고 불러오는 중임을 알린다.
            _view.SetFlying(true);
            _view.ShowMessage("불러오는 중...\n서버가 깨어나는 데 1분쯤 걸릴 수 있어요");
            try
            {
                var state = await new SessionService(backend).LoadAsync();
                return this != null ? state : null;
            }
            catch (ServiceException exception)
            {
                if (this != null)
                {
                    _view.ShowMessage($"불러오지 못했어요\n{exception.Message}");
                }

                return null;
            }
        }

        private void FillDevMoney(GameState state)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (state.Player.Money < _devStartMoney)
            {
                state.Player.EarnMoney(_devStartMoney - state.Player.Money);
            }
#endif
        }

        /// <summary>비행 중에 무대에서 일어나는 일을 화면에 알리고, 화면을 누르면 날갯짓하게 한다.</summary>
        private void ConnectFlight(FlightPresenter flight)
        {
            _director.Progressed += flight.ShowProgress;
            _director.PartPassed += flight.ShowPartPassed;
            _director.SpanFinished += flight.ShowSpan;
            _director.Dropped += flight.ShowDropped;
            _director.SkyHit += flight.ShowSkyHit;
            _director.Boosted += flight.ShowBoost;
            _director.Flapped += flight.ShowFlap;
            _director.AirborneChanged += _flightView.SetFlapping;
            _effects.TierReached += flight.ShowSpeedTier;
            _flightView.FlapRequested += _director.Flap;
        }

        /// <summary>상점에서 사거나 만든 것을 무대에 그린다.</summary>
        private void ConnectShop(UpgradeShop upgrades, PartShop parts, RampShop ramp, StageRules rules)
        {
            upgrades.Upgraded += () =>
            {
                _director.ResetStage();
                _board.Refresh(); // 슬라이드 높이가 바뀌면 파츠도 새 길에 맞춘다
            };
            parts.Toggled += _board.Show;
            parts.LayoutChanged += () => _board.Draw(rules.Parts.Layout);
            ramp.Toggled += isOpen =>
            {
                _director.SetEditView(isOpen);
                _ramp.HidePreview();
            };
            ramp.RampChanged += () =>
            {
                _director.RefreshRamp();
                _board.Refresh();
            };
        }
    }
}
