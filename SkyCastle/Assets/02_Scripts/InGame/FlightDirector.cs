using System;
using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>한 판의 연출: 펀치 → 슬라이드 → 비행(날갯짓) → 착지. 거리와 높이는 연출이 아니라 물리 시뮬레이션 결과다.</summary>
    public sealed class FlightDirector : MonoBehaviour
    {
        [SerializeField] private Transform _penguin;
        [SerializeField] private SpriteFrameAnimator _animator;
        [SerializeField] private SlideView _slide;
        [SerializeField] private RampView _ramp;
        [SerializeField] private BuildBoard _board;
        [SerializeField] private Scenery _scenery;
        [SerializeField] private Transform _slideRoot;
        [SerializeField] private Transform _groundRoot;
        [Tooltip("땅 뒤에 깔린 가로로 이어지는 바다. 땅이 지나간 자리를 채운다")]
        [SerializeField] private Transform _water;
        [SerializeField] private RegionGround _ground;
        [Tooltip("바다 그림 한 장의 가로 길이(유닛)")]
        [SerializeField] private float _waterTile = 12f;
        [SerializeField] private SplashEffect _splash;
        [SerializeField] private PunchMachine _punch;
        [SerializeField] private PenguinOutfit _outfit;
        [SerializeField] private WingFlapper _wings;
        [SerializeField] private SkyTraffic _sky;
        [SerializeField] private StageEffects _effects;
        [SerializeField] private PenguinIdle _idle;
        [SerializeField] private PopEffect _pop;
        [Tooltip("강화 상품의 외관: 날개·제트 팩·순풍 구름·복주머니")]
        [SerializeField] private UpgradeLook[] _looks;
        [SerializeField] private WindBuddy _wind;
        [SerializeField] private CloudPad _pad;
        [SerializeField] private Flicker _jet;
        [SerializeField] private BalloonBunch _balloons;
        [Tooltip("제트 팩이 한 번 불을 뿜는 모습을 보여 주는 시간(초)")]
        [SerializeField] private float _jetShow = 1.1f;
        [Tooltip("제트 분사나 구름 튕기기로 새로 난 길을 적어도 이 시간(초) 동안 보여 준다")]
        [SerializeField] private float _jetSeconds = 2.6f;
        [SerializeField] private float _bounceSeconds = 2f;
        [Tooltip("순풍이 확 부는 간격(초), 화면에서 앞으로 밀리는 거리(유닛), 그동안 빨라지는 비율, 잦아드는 시간(초)")]
        [SerializeField] private float _gustInterval = 1.3f;
        [SerializeField] private float _gustPush = 1.6f;
        [SerializeField] private float _gustHaste = 0.8f;
        [SerializeField] private float _gustFade = 0.6f;
        [Tooltip("펭귄이 펀치를 맞는 자리(슬라이드 맨 왼쪽 기준 화면 x)")]
        [SerializeField] private float _startX = -3.1f;
        [Tooltip("발사를 누른 뒤 펀치를 내지르기까지 기다리는 시간")]
        [SerializeField] private float _punchDelay = 0.4f;
        [Tooltip("슬라이드 중력 가속도 (유닛/초²)")]
        [SerializeField] private float _gravity = 9.8f;
        [Tooltip("슬라이드 마찰 (0~1). 클수록 느리다")]
        [Range(0, 0.9f)] [SerializeField] private float _friction = 0.2f;
        [Tooltip("비행 중 회전·위치가 따라오는 부드러움(초)")]
        [SerializeField] private float _smoothTime = 0.3f;
        [Tooltip("비행 중 펭귄이 머무는 화면 위치")]
        [SerializeField] private Vector2 _flightSpot = new Vector2(0, 2);
        [SerializeField] private float _groundY = -2.9f;
        [Tooltip("점프대 모양을 만들 때 화면이 오른쪽으로 옮겨 가는 거리. 슬라이드 끝과 점프대가 보이게 한다")]
        [SerializeField] private float _editShift = 3.5f;
        [Tooltip("화살표 버튼을 한 번 누를 때 화면이 옮겨 가는 거리")]
        [SerializeField] private float _panStep = 3f;
        [Tooltip("점프대 끝에서 화면 오른쪽 끝까지 비워 두는 거리. 다음 조각을 놓을 자리다")]
        [SerializeField] private float _editMargin = 2.5f;
        [Tooltip("놀러 가면 이 시간(초) 동안 펭귄을 가까이서 보여 준다")]
        [SerializeField] private float _greetSeconds = 1.5f;
        [Tooltip("화면에서 슬라이드를 타는 속력은 이 값까지는 그대로, 넘으면 로그로 눌러 보여 준다. 실제 속력은 몇만 m/s까지 커져서 그대로는 안 보인다")]
        [SerializeField] private float _visualKnee = 7f;
        [SerializeField] private float _visualLog = 3.4f;
        [Tooltip("땅에 꽂힐 때 펭귄이 얼음 속으로 박히는 깊이(유닛)")]
        [SerializeField] private float _stickDepth = 0.25f;
        [Tooltip("스프링을 밟고 트랙 위로 뛰어오르는 높이(유닛)와 시간(초)")]
        [SerializeField] private float _hopHeight = 2.2f;
        [SerializeField] private float _hopSeconds = 0.45f;
        [Tooltip("끊어진 다리를 건너뛰는 높이(유닛)")]
        [SerializeField] private float _leapHeight = 1.1f;
        [Tooltip("낙타등 봉우리에서 뜨는 높이(유닛)")]
        [SerializeField] private float _humpHeight = 1.3f;
        [Tooltip("끊어진 다리를 건너는 동안 이보다 많이 가라앉으면 못 건넌다(유닛)")]
        [SerializeField] private float _gapDrop = 0.35f;
        [Tooltip("점프대를 타는 빠르기")]
        [SerializeField] private RampRide _ride = new RampRide();
        [Tooltip("파츠가 붙은 자리의 경사를 잴 때 앞뒤로 보는 길이(유닛)")]
        [SerializeField] private float _slopeSpan = 0.5f;
        [Tooltip("발끝에서 몸 가운데까지의 높이(유닛). 공중제비의 축이다")]
        [SerializeField] private float _bodyCenter = 0.45f;
        [Tooltip("공중에서 눈에 보이는 회전은 이보다 빠르지 않다(초당 바퀴). 돈으로 세는 바퀴 수는 그대로다")]
        [SerializeField] private float _visualTurns = 3f;
        [Tooltip("날갯짓으로 비행이 길어져도 남은 재생 시간은 이보다 늘어나지 않는다(초)")]
        [SerializeField] private float _flapSeconds = 5f;
        [Tooltip("날갯짓·제트·구름으로 비행이 길어져도 한 비행의 재생 시간은 대략 이만큼을 넘지 않는다(초). 다 쓴 뒤에는 새 길을 아래 시간 안에 보여 준다")]
        [SerializeField] private float _longestSeconds = 13f;
        [SerializeField] private float _hurrySeconds = 1f;
        [Header("화면 속력")]
        [Tooltip("10m를 날 때와 가장 멀리(아래 자릿수) 날 때의 화면 속력(유닛/초)")]
        [SerializeField] private Vector2 _cruise = new Vector2(6f, 45f);
        [Tooltip("가장 빠른 속력이 되는 거리의 자릿수(16 = 1e16m)와 빨라지는 곡선. 1보다 작으면 초반에 더 빨리 빨라진다")]
        [SerializeField] private float _cruiseDigits = 16f;
        [SerializeField] private float _cruiseCurve = 0.7f;
        [Tooltip("그 자릿수를 넘으면 한 자리마다 더 빨라지는 속력과, 그렇게 더할 수 있는 최대 속력(유닛/초)")]
        [SerializeField] private Vector2 _cruiseBeyond = new Vector2(0.4f, 20f);
        [Tooltip("튀어나가는 순간 더 빨라지는 배율과 잦아드는 시간(초). 점프대에서 빨라진 만큼만 세지고, 느려졌으면 느린 채로 나간다")]
        [SerializeField] private float _burst = 1f;
        [SerializeField] private float _burstSeconds = 0.5f;
        [Tooltip("점프대에서 아무것도 얻지 못했을 때의 배율(0~1)과, 가장 세지는 데 필요한 점프대 속력 배율")]
        [Range(0, 1)] [SerializeField] private float _plainBurst = 0.4f;
        [SerializeField] private float _burstFull = 4f;
        [Tooltip("점프대에서 느려진 비행은 화면에서도 이만큼까지 느리고 낮게 난다")]
        [Range(0.1f, 1)] [SerializeField] private float _weakest = 0.25f;
        [Tooltip("땅을 향해 발사해 곧바로 꽂힐 때의 재생 시간(초)")]
        [SerializeField] private float _plungeSeconds = 0.35f;
        [Tooltip("힘이 하나도 없을 때 비행 재생 시간의 비율")]
        [Range(0.1f, 1)] [SerializeField] private float _weakSeconds = 0.5f;
        [Tooltip("땅에 닿기 전 이 시간(초)부터 느려지고, 가장 빠른 비행은 이 배율까지 느려진다. 기물을 노릴 틈을 준다")]
        [SerializeField] private float _brakeSeconds = 0.8f;
        [Range(0.1f, 1)] [SerializeField] private float _brake = 0.45f;
        [Tooltip("꼭대기처럼 천천히 움직이는 곳을 원래보다 이 배율까지만 빨리 감는다")]
        [SerializeField] private float _maxHaste = 4f;
        [Tooltip("위아래로 움직이는 길은 앞으로 가는 길의 이 배율까지만 늘려 보여 준다")]
        [SerializeField] private float _maxClimb = 0.8f;
        [Header("비행 화면")]
        [Tooltip("높이 1m를 화면에서 적어도 이만큼(유닛), 꼭대기는 적어도 아래 높이만큼 올려 보여 준다. 높이 날 때 땅이 화면에서 벗어나게 한다")]
        [SerializeField] private float _minRise = 0.14f;
        [SerializeField] private float _minPeak = 28f;
        [Tooltip("날갯짓할 때 화면에서 펭귄이 들썩이는 높이(유닛)와 가라앉는 시간(초)")]
        [SerializeField] private float _flapBounce = 0.5f;
        [SerializeField] private float _flapSettle = 0.25f;
        [Tooltip("땅에 닿기까지 이 시간(초)보다 적게 남으면 하늘에서 새로 다가오는 것이 없다")]
        [SerializeField] private float _skyQuiet = 2f;
        [Tooltip("위로 미는 것은 앞으로도, 앞으로 미는 것은 위로도 이 비율만큼 민다")]
        [Range(0, 1)] [SerializeField] private float _skySideways = 0.4f;
        [Tooltip("발사 각도를 재는 길 끝부분의 길이(유닛)")]
        [SerializeField] private float _exitSpan = 0.6f;
        [Tooltip("점프대 끝이 이 각도(도) 이상 위를 향해야 스프링이 다 듣는다. 평평하거나 아래를 향하면 듣지 않는다")]
        [SerializeField] private float _springAngle = 30f;
        [Tooltip("오르막에서 이 속력 밑으로는 떨어지지 않고 기어 올라간다")]
        [SerializeField] private float _minSpeed = 0.5f;
        [Header("움직임 연출")]
        [Tooltip("한 바퀴 구르는 빠르기(초당 각도). 튀어나갈 때, 속도 단계가 오를 때, 나쁜 것에 부딪힐 때 구른다")]
        [SerializeField] private float _rollSpeed = 900f;
        [Tooltip("구르는 각도가 이만큼(도) 남을 때까지 웅크리고 있다가 몸을 편다")]
        [SerializeField] private float _tuckAngle = 70f;
        [Tooltip("머리부터 꽂혔을 때의 기울기(도)와 땅에서 발끝까지의 높이(유닛)")]
        [SerializeField] private float _stuckAngle = -165f;
        [SerializeField] private float _stuckHeight = 1.05f;
        [Tooltip("기물에는 땅보다 이만큼 얕게 박힌다(유닛). 뾰족한 기물 뒤에 숨은 것처럼 보이지 않게 한다")]
        [SerializeField] private float _propRise = 0.38f;
        [Tooltip("처박힌 구멍과, 구멍이 지평선보다 아래에 있는 거리(유닛)")]
        [SerializeField] private LandHole _hole;
        [SerializeField] private float _holeDrop = 0.4f;
        [Tooltip("꽂힌 뒤 빠져나오는 연기와, 빠져나와 서는 자리가 구멍보다 앞(아래)인 거리(유닛)")]
        [SerializeField] private LandingAct _landing;
        [SerializeField] private float _standDrop = 0.7f;
        [Tooltip("출발대에서 이만큼(유닛)보다 가까이 떨어지면 왼쪽 구경꾼은 오지 않는다. 슬라이드와 겹친다")]
        [SerializeField] private float _crowdRoom = 14f;
        [Tooltip("펀치에 맞는 순간과 하늘에서 부딪히는 순간 멈칫하는 시간(초)")]
        [SerializeField] private float _punchStop = 0.07f;
        [SerializeField] private float _bumpStop = 0.05f;
        [Tooltip("가장 빠르게 떨어졌을 때 박히는 깊이(유닛)")]
        [SerializeField] private float _deepStick = 0.5f;
        [Tooltip("올라갈 때 길쭉해지고 떨어질 때 납작해지는 정도")]
        [SerializeField] private float _riseStretch = 0.2f;
        [SerializeField] private float _fallSquash = 0.14f;
        [Tooltip("땅에 닿기 전 허우적거리는 시간(초), 각도, 빠르기")]
        [SerializeField] private float _flailSeconds = 1.1f;
        [SerializeField] private float _flailAngle = 15f;
        [SerializeField] private float _flailSpeed = 36f;

        private const float Limp = 0.75f; // 점프대에서 이보다 느려지면 힘이 빠진 것으로 본다

        private IStageStats _stats;
        private IRewardReceiver _rewards;
        private IRampShape _shape;
        private readonly List<Vector3> _path = new List<Vector3>();
        private readonly List<double> _speeds = new List<double>();
        private readonly List<PartPass> _passes = new List<PartPass>();
        private IReadOnlyList<RampStep> _steps;
        private int _loops;
        private double _loopGain;
        private PieceKind? _fellFrom; // 속력이 모자라 떨어진 조각
        private bool _airborne;
        private int _pendingFlaps;
        private double _lift;
        private double _spinRate;
        private double _magnet;
        private double _float;
        private int _balloonCount;
        private readonly List<double> _bounces = new List<double>();
        private float _hopTime;
        private float _hopPeak;
        private float _hopSpin;
        private int _artEnd;
        private bool _editing;
        private bool _flying;
        private bool _landed; // 비행을 마치고 아직 출발대로 돌아오지 않았다
        private double _push;
        private Vector2 _camera;
        private Vector2 _editCamera;
        private int _slideStart;
        private float _exitAngle;
        private bool _visiting; // 다른 펭귄의 무대를 보고 있다
        private int _greeting; // 무대를 바꾸거나 화면을 옮길 때마다 는다. 기다리던 인사를 그만둔다
        private float _roll; // 남은 구르기 각도

        /// <summary>비행 중 지금까지 날아간 거리(m), 올라간 최고 높이(m), 돈 바퀴 수, 날갯짓 횟수.</summary>
        public event Action<double, double, double, int> Progressed;
        /// <summary>공중에 떠서 날갯짓할 수 있게 되었다(true) / 땅에 닿았다(false).</summary>
        public event Action<bool> AirborneChanged;
        public event Action Flapped;
        /// <summary>점프대의 긴 내리막을 다 내려왔거나, 느려진 채로 점프대 끝에 닿았다. 값은 점프대에 들어선 뒤 속력이 모두 몇 배가 되었는가.</summary>
        public event Action<double> Dropped;
        /// <summary>루프·끊어진 다리를 지났다(true) / 속력이 모자라 떨어졌다(false).</summary>
        public event Action<PieceKind, bool> SpanFinished;
        /// <summary>하늘에서 무언가에 부딪혔다.</summary>
        public event Action<SkyObject> SkyHit;
        /// <summary>강화나 구름이 거리를 늘려 주는 순간. 뒤 값은 덕분에 더 가는 거리(m).</summary>
        public event Action<BoostKind, double> Boosted;
        /// <summary>슬라이드를 타다가 파츠를 지나갔다.</summary>
        public event Action<PartKind, double> PartPassed;
        public event Action<FlightResult> Finished;

        public void Initialize(IStageStats stats, IRewardReceiver rewards, IRampShape shape)
        {
            _stats = stats;
            _rewards = rewards;
            _shape = shape;
            ResetStage();
        }

        /// <summary>다른 펭귄의 무대를 그린다. 펭귄을 잠깐 가까이 보여 준 뒤 물러난다.</summary>
        public async void Visit(IStageStats stats, IRampShape shape)
        {
            SwitchStage(stats, shape, true);
            _idle.Cheer(); // 손님을 반긴다
            _effects.Portrait(_penguin.position);
            var greeting = _greeting;
            await Awaitable.WaitForSecondsAsync(_greetSeconds);
            if (this != null && greeting == _greeting)
            {
                _effects.StepBack();
            }
        }

        /// <summary>내 무대로 돌아온다.</summary>
        public void Return(IStageStats stats, IRampShape shape)
        {
            SwitchStage(stats, shape, false);
            _effects.Arrive();
        }

        private void SwitchStage(IStageStats stats, IRampShape shape, bool visiting)
        {
            _stats = stats;
            _shape = shape;
            _visiting = visiting;
            _editing = false;
            _editCamera = Vector2.zero;
            _greeting++;
            ResetStage();
        }

        /// <summary>날갯짓. 공중에 떠 있을 때만 듣는다. 횟수 제한은 없다.</summary>
        public void Flap()
        {
            if (_airborne)
            {
                _pendingFlaps++;
            }
        }

        /// <summary>펭귄을 출발대에 다시 세운다.</summary>
        public void ResetStage()
        {
            ApplyCamera(Vector2.zero); // 점들은 카메라가 제자리일 때 잰다
            _splash.gameObject.SetActive(false);
            _hole.Close();
            _landing.Clear();
            _roll = 0;
            _effects.Clear();
            _slide.Show(_stats.UpgradeLevel("length"));
            DrawRamp(_shape.RampSteps);
            _scenery.ResetSky();
            _ground.ResetGround();
            _sky.Clear();
            _slideStart = SlideStart(_startX);
            var start = _slide.Point(_slideStart);
            _punch.Place(_slide.Point(0));
            _punch.Show(_stats.UpgradeLevel("punch"));
            _punch.Rest();
            _outfit.Show(_stats.UpgradeLevel("body"), _stats.UpgradeLevel("flap"));
            _effects.SetBulk(_outfit.Bulk);
            foreach (var look in _looks)
            {
                look.Show(_stats.UpgradeLevel(look.Id));
            }

            _pad.Hide();
            _jet.Stop();
            _outfit.Settle();
            _effects.SetCoinTrail(_stats.UpgradeLevel("gold"));
            _balloons.Show(0);
            _wings.Spread(false);
            _penguin.SetPositionAndRotation(start, Quaternion.identity);
            _wind.Rest();
            _idle.Begin(start);
            _animator.Cut("idle");
            ApplyCamera(_editCamera);
            var home = !_editing && _editCamera.x <= 0.01f;
            _penguin.gameObject.SetActive(home); // 화면을 옮겨 둔 동안은 출발대가 안 보이니 펭귄도 숨긴다
            _wind.SetVisible(home);
            if (_landed && !_flying)
            {
                _landed = false;
                _effects.Arrive();
            }
        }

        /// <summary>점프대 모양을 만드는 동안 화면을 옮겨 슬라이드 끝과 점프대가 보이게 한다.</summary>
        public void SetEditView(bool editing)
        {
            var changed = _editing != editing;
            _editing = editing;
            if (changed && !editing)
            {
                _editCamera = Vector2.zero; // 탭을 나오면 화면을 제자리로
            }

            ResetStage();
            if (editing)
            {
                FocusRampEnd();
            }
        }

        /// <summary>점프대 조각이 바뀌었다. 다시 그리고, 만드는 중이면 끝 조각이 보이게 카메라를 옮긴다.</summary>
        public void RefreshRamp()
        {
            DrawRamp(_shape.RampSteps);
            if (_editing)
            {
                FocusRampEnd();
            }
        }

        /// <summary>지금 점프대로 발사하면 어디까지 가는지 미리 계산한다. 화면은 바뀌지 않는다.</summary>
        public FlightForecast Forecast() => Forecast(_stats, _shape.RampSteps);

        /// <summary>at번째 조각을 pieceId로 바꾸거나(at이 조각 수면 끝에 붙이고) 발사하면 어디까지 가는지.</summary>
        public FlightForecast Forecast(string pieceId, int at) => Forecast(_stats, _shape.RampStepsWith(pieceId, at));

        /// <summary>강화 상태가 stats였다면 어디까지 가는지. 강화를 사기 전에 견주어 볼 때 쓴다.</summary>
        public FlightForecast Forecast(IStageStats stats) => Forecast(stats, _shape.RampSteps);

        private FlightForecast Forecast(IStageStats stats, IReadOnlyList<RampStep> steps)
        {
            var camera = _camera;
            var current = _stats;
            _stats = stats;
            ApplyCamera(Vector2.zero);
            _slide.Show(_stats.UpgradeLevel("length"));
            DrawRamp(steps);
            _push = _stats.PushSpeed;
            BuildPath();
            BuildSpeeds();
            var flight = CreateFlight();
            flight.Finish();
            var distance = _path[_path.Count - 1].x - _path[0].x + flight.Path.Range;
            var angle = SegmentAngle(_path.Count - 1);
            _stats = current;
            _slide.Show(_stats.UpgradeLevel("length"));
            DrawRamp(_shape.RampSteps);
            ApplyCamera(camera);
            return new FlightForecast(Math.Min(distance, Player.Limit), Math.Min(flight.Peak, Player.Limit), _ride.Total, angle, _fellFrom);
        }

        private void DrawRamp(IReadOnlyList<RampStep> steps)
        {
            _steps = steps;
            _ramp.Draw(steps);
        }

        /// <summary>대기 중(어느 탭이든) 화면을 좌우로 옮긴다. direction은 -1(왼쪽) 또는 1(오른쪽).</summary>
        public void PanEditView(int direction)
        {
            if (_flying)
            {
                return;
            }

            _greeting++;
            _editCamera.x = Mathf.Clamp(_editCamera.x + direction * _panStep, 0, MaxEditX());
            _editing = _visiting ? _editCamera.x > 0 : _editing; // 놀러 가서는 점프대로 옮기면 만들 때처럼 물러나서 본다
            ResetStage();
            if (_editing)
            {
                LookAt(_editCamera.x, _editCamera.x, SurveyRamp());
            }

            if (_visiting)
            {
                // 물러나서 보면 출발대도 보이므로, 옮긴 만큼 펭귄도 함께 옮겨 세운다
                var stand = _slide.Point(_slideStart);
                _penguin.position = stand;
                _penguin.gameObject.SetActive(true);
                _idle.Begin(stand);
            }
        }

        /// <summary>카메라가 제자리(0,0)일 때의 점프대 맨 끝 좌표. 조각이 없으면 슬라이드 끝.</summary>
        private Vector3 RampEndWorld()
        {
            var end = _ramp.Count > 0 ? _ramp.Point(_ramp.Count - 1) : _slide.Point(_slide.PointCount - 1);
            return end + new Vector3(_camera.x, _camera.y, 0);
        }

        private float MaxEditX() => Mathf.Max(_editShift, RampEndWorld().x - _editMargin);

        /// <summary>슬라이드 끝부터 점프대 전체가 보이게 물러난다. 너무 길면 끝 조각이 오른쪽에 오게 옮긴다.</summary>
        private void FocusRampEnd()
        {
            var view = SurveyRamp();
            var from = _slide.Point(_slide.PointCount - 1).x + _camera.x;
            var to = RampEndWorld().x + _editMargin;
            LookAt(Mathf.Max(_editShift, to - from > view.width ? to - view.width / 2 : (from + to) / 2), to, view);
        }

        /// <summary>x가 화면 가운데에 오게 옮긴다. 그 화면에 보이는 점프대가 너무 높으면 위로 따라 올라가되, focus에 가장 가까운 점은 늘 보인다.</summary>
        private void LookAt(float x, float focus, Rect view)
        {
            var highest = 0f;
            var focused = 0f;
            var nearest = float.MaxValue;
            for (var i = 0; i < _ramp.Count; i++)
            {
                var point = _ramp.Point(i) + (Vector3)_camera;
                highest = Mathf.Abs(point.x - x) < view.width / 2 ? Mathf.Max(highest, point.y) : highest;
                if (Mathf.Abs(point.x - focus) < nearest)
                {
                    nearest = Mathf.Abs(point.x - focus);
                    focused = point.y;
                }
            }

            _editCamera = new Vector2(x, Mathf.Max(0, Mathf.Min(highest - view.yMax, focused - view.yMin)));
            ApplyCamera(_editCamera);
        }

        private Rect SurveyRamp()
        {
            var from = _slide.Point(_slide.PointCount - 1);
            var box = new Rect(from.x, _groundY, RampEndWorld().x - _camera.x + _editMargin - from.x, 0);
            for (var i = 0; i < _ramp.Count; i++)
            {
                box.yMax = Mathf.Max(box.yMax, _ramp.Point(i).y + _camera.y);
            }

            return _effects.Survey(box);
        }

        public async Awaitable LaunchAsync()
        {
            _editing = false;
            _flying = true;
            _editCamera = Vector2.zero;
            ResetStage();
            _idle.End();
            _push = _stats.PushSpeed;
            await PunchAsync();
            BuildPath();
            BuildSpeeds();
            await SlideAsync();
            await FlyAsync(CreateFlight(), _path[_path.Count - 1].x - _path[0].x);
            _flying = false;
            _landed = true;
        }

        /// <summary>길 끝의 속력·각도·높이로 비행을 시작한다. 루프나 끊어진 다리에서 떨어지면 그 자리에서 힘없이 떨어진다.</summary>
        private Flight CreateFlight()
        {
            var end = _path.Count - 1;
            var angle = _fellFrom != null ? 0 : SegmentAngle(end) * Mathf.Deg2Rad;
            var speed = _fellFrom != null ? _minSpeed : _speeds[end] * _stats.LaunchMultiplier;
            var lift = _fellFrom != null ? 0 : speed * _lift * Mathf.Clamp01(SegmentAngle(end) / _springAngle); // 끝이 위를 향한 만큼만 뛰어오른다
            var launch = new FlightState(0, 0, Math.Max(0, _path[end].y - _groundY),
                speed * Math.Cos(angle), speed * Math.Sin(angle) + lift);
            return new Flight(launch, _gravity, _stats.Physics.Lighter(_float), _bounces);
        }

        /// <summary>펀치를 맞고 미끄러지기 시작하는 점.</summary>
        private int SlideStart(float x)
        {
            var index = 1;
            while (index < _slide.PointCount - 2 && _slide.Point(index).x < x)
            {
                index++;
            }

            return index;
        }

        /// <summary>잠깐 서 있다가 펀치 기계가 주먹을 내질러 펭귄을 밀쳐 낸다. 맞는 순간부터 미끄러진다.</summary>
        private async Awaitable PunchAsync()
        {
            _animator.Cut("brace"); // 맞기 전에 움찔한다
            _effects.Brace(_penguin.position);
            await Awaitable.WaitForSecondsAsync(_punchDelay, destroyCancellationToken);
            _punch.Strike(Shown(_push));
            while (!_punch.Hit)
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            _pop.Play();
            _animator.Play("hit"); // 등이 우그러진 모습으로 멈칫한다
            _effects.Hit(_penguin.position);
            _effects.Punch(_penguin.position + Vector3.up * _bodyCenter, _punch.Power(Shown(_push)));
            await Awaitable.WaitForSecondsAsync(_punchStop, destroyCancellationToken);
        }

        /// <summary>슬라이드(펀치 맞은 지점부터)와 점프대를 이은 길. 카메라가 제자리일 때의 좌표다.</summary>
        private void BuildPath()
        {
            _path.Clear();
            for (var i = _slideStart; i < _slide.PointCount; i++)
            {
                _path.Add(_slide.Point(i));
            }

            _artEnd = _path.Count - 1;
            for (var i = 0; i < _ramp.Count; i++)
            {
                _path.Add(_ramp.Point(i));
            }
        }

        /// <summary>
        /// 길의 점마다 속력을 구한다. 슬라이드에서는 내려온 만큼 에너지 보존으로 빨라지고 올라가면 느려지며, 마찰은 에너지를 깎는다.
        /// 점프대에서는 높이와 가파르기가 속력에 곱해진다(RampRide).
        /// 파츠는 지나가는 자리에서 작동하므로 붙인 순서와 자리에 따라 결과가 달라진다.
        /// </summary>
        private void BuildSpeeds()
        {
            FindPasses();
            _ride.Build(_ramp, _path[_artEnd], _stats);
            _speeds.Clear();
            _spinRate = 0;
            _magnet = 0;
            _float = 0;
            _balloonCount = 0;
            _bounces.Clear();
            var lift = 1.0;
            var energy = _push * _push;
            var next = 0;
            var piece = 0;
            _loops = 0;
            _loopGain = 0;
            _fellFrom = null;
            for (var i = 0; i < _path.Count; i++)
            {
                var point = i - _artEnd - 1; // 점프대 길에서의 번호
                if (i > 0 && (point < 0 || _ramp.IsLoop(point)))
                {
                    var pull = point < 0 ? _stats.SlidePull : 1; // 슬라이드 높이기는 슬라이드에서만 듣는다
                    energy += 2 * _gravity * (1 - _friction) * pull * (_path[i - 1].y - _path[i].y);
                    if (point >= 0)
                    {
                        energy *= Squared(_ride.Gain(point)); // 회오리는 돌면서 내려간다
                    }
                }
                else if (i > 0)
                {
                    energy = Math.Max(energy, _minSpeed * _minSpeed) * _ride.Gain(point) * _ride.Gain(point);
                }

                while (next < _passes.Count && _passes[next].Index == i)
                {
                    var pass = _passes[next++];
                    energy = Math.Max(energy, _minSpeed * _minSpeed);
                    switch (pass.Kind)
                    {
                        case PartKind.Speed:
                        case PartKind.Tunnel:
                        case PartKind.Cannon:
                            energy *= Squared(1 + pass.Effect);
                            break;
                        case PartKind.Spring:
                            lift *= 1 + pass.Effect;
                            break;
                        case PartKind.Spin:
                            _spinRate += pass.Effect * Math.Sqrt(energy);
                            break;
                        case PartKind.Magnet:
                            _magnet += pass.Effect;
                            break;
                        case PartKind.Balloon:
                            _float += pass.Effect;
                            _balloonCount += pass.View.Level;
                            break;
                        case PartKind.Cloud:
                            _bounces.Add(pass.Effect);
                            break;
                    }
                }

                _speeds.Add(Math.Max(_minSpeed, Math.Sqrt(Math.Max(0, energy))));
                _fellFrom = FallsFrom(i, energy);
                if (_fellFrom != null)
                {
                    _path.RemoveRange(i + 1, _path.Count - i - 1);
                    _passes.RemoveRange(next, _passes.Count - next);
                    break;
                }

                for (; piece < _steps.Count && _artEnd + 1 + _ramp.PieceEnd(piece) == i; piece++)
                {
                    var step = _steps[piece];
                    _loopGain += step.MoneyGain;
                    _loops += step.Loops;
                    energy *= Math.Pow(1 - _stats.LoopLoss, step.Loops);
                }
            }

            _lift = lift - 1;
            _ride.Pace(_speeds, _path, _artEnd, VisualSpeed(Shown(_speeds[Math.Min(_artEnd, _speeds.Count - 1)])));
        }

        private static double Squared(double value) => value * value;

        /// <summary>길의 index번째 점이 얼마나 가파른가(-1~1). 올라가면 +.</summary>
        private float Steepness(int index)
        {
            var from = index;
            var to = index;
            while (from > 0 && (_path[index] - _path[from]).sqrMagnitude < _slopeSpan * _slopeSpan)
            {
                from--;
            }

            while (to < _path.Count - 1 && (_path[index] - _path[to]).sqrMagnitude < _slopeSpan * _slopeSpan)
            {
                to++;
            }

            return (_path[to] - _path[from]).normalized.y;
        }

        /// <summary>
        /// 루프를 도는 동안 원심력이 중력을 못 이기면 길에서 떨어진다: v² + g × r × (원 안쪽 방향의 위쪽 성분) 이 0보다 작을 때.
        /// 꼭대기에서는 v²이 g × r보다 커야 한다.
        /// 끊어진 다리는 건너는 동안(너비 ÷ 속력) 가라앉는 깊이 g × t² ÷ 2가 _gapDrop보다 크면 떨어진다.
        /// </summary>
        private PieceKind? FallsFrom(int index, double energy)
        {
            var point = index - _artEnd - 1;
            foreach (var span in _ramp.Spans)
            {
                if (point <= span.Start || point > span.End)
                {
                    continue;
                }

                if (span.Kind == PieceKind.Gap && point == span.Middle
                    && _gravity * span.Size * span.Size > 2 * _gapDrop * Math.Max(energy, _minSpeed * _minSpeed))
                {
                    return PieceKind.Gap;
                }

                if (!span.IsLoop)
                {
                    continue;
                }

                var direction = (_path[index] - _path[index - 1]).normalized;
                if (energy < _minSpeed * _minSpeed || energy + _gravity * span.Size * direction.x < 0)
                {
                    return span.Kind;
                }
            }

            return null;
        }

        /// <summary>붙인 파츠를 펭귄이 만나는 순서대로 늘어놓는다. 카메라가 제자리일 때 부른다.</summary>
        private void FindPasses()
        {
            _passes.Clear();
            foreach (var part in _board.Parts)
            {
                var index = 0;
                for (var i = 1; i < _path.Count; i++) // 루프가 있으면 x가 앞뒤로 오가므로 가장 가까운 점을 찾는다
                {
                    if ((_path[i] - part.transform.position).sqrMagnitude < (_path[index] - part.transform.position).sqrMagnitude)
                    {
                        index = i;
                    }
                }

                var kind = _stats.PartKindOf(part.Id);
                _passes.Add(new PartPass(part, kind, _stats.PartEffect(part.Slot) * SlopeFit(kind, index), index));
            }

            _passes.Sort((a, b) => a.Index.CompareTo(b.Index));
        }

        /// <summary>그 자리의 경사가 파츠에 얼마나 맞는가(0~1). 얼음 터널은 내리막, 대포는 오르막이 가파를수록 세다.</summary>
        private double SlopeFit(PartKind kind, int index) =>
            kind == PartKind.Tunnel ? Math.Max(0, -Steepness(index)) : kind == PartKind.Cannon ? Math.Max(0, Steepness(index)) : 1;

        /// <summary>segment까지 오는 동안 지나간 파츠를 작동시킨다.</summary>
        private int TriggerParts(int next, int segment)
        {
            while (next < _passes.Count && _passes[next].Index <= segment)
            {
                var pass = _passes[next++];
                pass.View.Trigger(pass.Kind);
                if (pass.Kind == PartKind.Spring)
                {
                    BeginHop(_hopHeight, 360);
                }
                else if (pass.Kind == PartKind.Cannon)
                {
                    _effects.Cannon(_penguin.position);
                }

                PartPassed?.Invoke(pass.Kind, pass.Effect);
            }

            return next;
        }

        private void BeginHop(float peak, float spin)
        {
            _hopTime = 0;
            _hopPeak = peak;
            _hopSpin = spin;
        }

        /// <summary>스프링을 밟거나 끊어진 다리를 건너며 뛰어오른 높이. spin은 그동안 앞으로 돈 각도.</summary>
        private float Hop(out float spin)
        {
            _hopTime += Time.deltaTime;
            var t = Mathf.Clamp01(_hopTime / _hopSeconds);
            spin = -_hopSpin * Mathf.SmoothStep(0, 1, t);
            return _hopPeak * 4 * t * (1 - t);
        }

        /// <summary>길의 index에서 나아가는 방향(도). 손그림 선은 점 하나하나가 떨려서, 뒤로 _exitSpan만큼 떨어진 점부터의 방향으로 잰다.</summary>
        private float SegmentAngle(int index)
        {
            var from = index;
            while (from > 0 && (_path[index] - _path[from]).sqrMagnitude < _exitSpan * _exitSpan)
            {
                from--;
            }

            var direction = _path[index] - _path[from];
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        /// <summary>끝없이 커지는 속력을 연출에 쓸 때는 float이 담을 수 있는 데까지만 본다.</summary>
        private static float Shown(double speed) => (float)Math.Min(speed, 1e30);

        /// <summary>실제 속력(m/s)을 화면에서 보이는 속력으로. 낮은 속력은 그대로, 높은 속력은 로그로 눌러 슬라이드가 순식간에 끝나지 않게 한다.</summary>
        private float VisualSpeed(float speed) =>
            speed <= _visualKnee ? speed : _visualKnee + _visualLog * Mathf.Log(1 + (speed - _visualKnee) / _visualKnee);

        /// <summary>점프대 구간에서는 펭귄이 화면에 머물고 카메라가 따라간다.</summary>
        private Vector2 FollowCamera(int segment, Vector3 point)
        {
            if (segment < _artEnd)
            {
                return Vector2.zero;
            }

            var pin = _path[_artEnd];
            return new Vector2(Mathf.Max(0, point.x - pin.x), Mathf.Max(0, point.y - pin.y));
        }

        private async Awaitable SlideAsync()
        {
            _animator.Play("slide");
            var last = _path.Count - 1;
            var segment = 0;
            var along = 0f; // 현재 구간 안에서 간 거리
            var next = 0;
            var entered = 0; // 들어간 특별한 조각 수와 다 지난 수
            var cleared = 0;
            var dropped = 0;
            _hopTime = _hopSeconds;
            while (segment < last)
            {
                var from = _path[segment];
                var to = _path[segment + 1];
                var length = Vector3.Distance(from, to);
                var speed = segment > _artEnd ? _ride.ScreenSpeed(segment - _artEnd - 1)
                    : VisualSpeed(Mathf.Lerp(Shown(_speeds[segment]), Shown(_speeds[segment + 1]), length > 0 ? along / length : 0));
                along += speed * Time.deltaTime;
                while (along >= length && segment < last)
                {
                    along -= length;
                    segment++;
                    if (segment >= last)
                    {
                        break;
                    }

                    from = _path[segment];
                    to = _path[segment + 1];
                    length = Vector3.Distance(from, to);
                }

                if (segment >= last)
                {
                    break;
                }

                var point = Vector3.Lerp(from, to, length > 0 ? along / length : 0);
                var camera = FollowCamera(segment, point);
                ApplyCamera(camera);
                next = TriggerParts(next, segment);
                if (entered < _ramp.Spans.Count && segment >= _artEnd + 1 + _ramp.Spans[entered].Start)
                {
                    EnterSpan(entered++);
                }

                var hop = Hop(out var spin);
                _penguin.position = new Vector3(point.x - camera.x, point.y - camera.y + hop, 0);
                _effects.Slide(_penguin.position, to - from, speed, _hopTime >= _hopSeconds, (float)segment / last,
                    segment > _artEnd ? _ride.Thrill(speed) : -1);
                Face(to - from);
                var center = _penguin.up * _bodyCenter;
                _penguin.Rotate(0, 0, spin);
                _penguin.position += center - _penguin.up * _bodyCenter; // 발끝이 아니라 몸 가운데를 축으로 돈다
                if (cleared < _ramp.Spans.Count && segment >= _artEnd + 1 + _ramp.Spans[cleared].End)
                {
                    ClearSpan(cleared++);
                }

                while (dropped < _ride.Drops.Count && segment >= _artEnd + 1 + _ride.Drops[dropped].Point)
                {
                    FinishDrop(_ride.Drops[dropped++]);
                }

                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            TriggerParts(next, last);
            var finish = _path[last];
            var finishCamera = FollowCamera(last, finish);
            ApplyCamera(finishCamera);
            _penguin.position = new Vector3(finish.x - finishCamera.x, finish.y - finishCamera.y + Hop(out _), 0);
            _exitAngle = SegmentAngle(last);
            if (_fellFrom != null)
            {
                SpanFinished?.Invoke(_fellFrom.Value, false);
                return;
            }

            while (cleared < _ramp.Spans.Count) // 너무 빨라 한 프레임에 지나친 것
            {
                ClearSpan(cleared++);
            }

            while (dropped < _ride.Drops.Count)
            {
                FinishDrop(_ride.Drops[dropped++]);
            }

            if (_ride.Exit < Limp)
            {
                Dropped?.Invoke(_ride.Exit); // 느려진 채로 끝에 닿았다
            }
        }

        /// <summary>특별한 구간에 들어섰다. 끊어진 다리는 훌쩍 뛰어 건너고, 낙타등은 꼭대기에서 붕 뜬다. 이미 떠 있으면 다음 봉우리는 그대로 넘어간다.</summary>
        private void EnterSpan(int index)
        {
            _effects.EnterSpan();
            if (_ramp.Spans[index].Kind == PieceKind.Gap)
            {
                BeginHop(_leapHeight, 0);
            }
            else if (_ramp.Spans[index].Kind == PieceKind.Hump && _hopTime >= _hopSeconds)
            {
                BeginHop(_humpHeight, 0);
            }
        }

        private void ClearSpan(int index)
        {
            if (_ramp.Spans[index].Last)
            {
                SpanFinished?.Invoke(_ramp.Spans[index].Kind, true);
            }
        }

        private void FinishDrop(RampDrop drop)
        {
            const double Thrilling = 4; // 이만큼 빨라지면 가장 세게 연출한다
            _effects.Swoop(_penguin.position, Mathf.Clamp01((float)(Math.Log(drop.Gain) / Math.Log(Thrilling))));
            Dropped?.Invoke(drop.Total);
        }

        /// <summary>
        /// 비행 경로를 재생한다. 경로의 모양(발사각, 꼭대기 높이, 떨어지는 각도)은 물리 그대로이고,
        /// 몇 m가 화면 몇 유닛인지(scale)와 재생 속도(rate)만 날아갈 거리에 맞춘다.
        /// 날갯짓하면 그 순간부터의 경로가 새로 계산되므로, 지금 자리를 새 출발점으로 삼아 이어서 재생한다.
        /// </summary>
        private async Awaitable FlyAsync(Flight flight, double slideMeters)
        {
            _animator.Play("fly");
            _wings.Spread(true);
            _outfit.Fly(true);
            var vigor = Vigor();
            _roll = vigor > Limp ? 360 : 0; // 힘없이 나가면 구르지도 못한다
            var tier = 0;
            var zone = 0;
            _effects.Launch(_penguin.position, vigor);
            _pendingFlaps = 0;
            _airborne = true;
            AirborneChanged?.Invoke(true);
            var path = flight.Path;
            var range = Math.Max(0.1, path.Range);
            var shortest = Mathf.Lerp(_plungeSeconds, 1.5f, (float)path.EndTime); // 땅으로 곧장 쏘았으면 뜸 들이지 않고 꽂힌다
            var seconds = Mathf.Clamp((float)Math.Min(path.EndTime, 2 + Math.Log10(1 + path.EndTime)), shortest, 8f) * Mathf.Lerp(_weakSeconds, 1, vigor);
            var rate = Math.Max(0.01, path.EndTime) / seconds; // 화면 1초에 흐르는 비행 시간
            var cruise = CruiseSpeed(range) * vigor;
            var scale = cruise * seconds / range; // 1m가 화면 몇 유닛인가
            var rise = RiseScale(scale, path.Peak, cruise * seconds, vigor);
            var leftSeconds = seconds;
            var windy = _stats.UpgradeLevel("tailwind") > 0;
            var winged = _stats.UpgradeLevel("wing") > 0;
            var windShare = flight.WindShare;
            var glideShare = flight.GlideShare;
            var gust = 0f;
            var nextGust = _gustInterval * 0.5f;
            var gusted = false;
            var glided = false;
            _wind.Follow();
            _balloons.Show(_balloonCount);
            _sky.Magnet = (float)_magnet;
            var pace = ScreenLength(path, scale, rise) / seconds; // 화면에서 이 속력으로 움직이면 제시간에 도착한다
            var kick = LaunchKick(pace);
            var step = 0.0;
            var startScreen = _penguin.position;
            var startCamera = _camera; // 점프대를 지나며 이미 카메라가 움직였을 수 있다
            var position = new Vector2(startScreen.x + startCamera.x, startScreen.y + startCamera.y);
            var origin = position; // 지금 경로가 시작된 화면 자리
            var topY = Mathf.Max(_flightSpot.y, startScreen.y); // 이 높이를 넘으면 카메라가 따라 올라간다
            var spinVelocity = 0f;
            var angle = Mathf.DeltaAngle(0, _exitAngle);
            var heading = angle;
            var spun = 0f;
            var bounce = 0f;
            var peak = 0.0;
            var played = 0f;
            var skyGain = 0.0;
            SkyObject bumped = null;
            var stopped = false;
            for (var time = 0.0; ; time += step)
            {
                var hold = 0f; // 새로 난 길을 적어도 이만큼은 보여 준다
                if (time >= path.EndTime)
                {
                    var cloud = flight.CloudMeters;
                    time = path.EndTime;
                    if (!flight.TryBounce())
                    {
                        break;
                    }

                    position = new Vector2(origin.x + (float)(scale * (path.Range - path.Start.X)), _groundY);
                    var ground = new Vector3(position.x - _camera.x, _groundY - _camera.y, 0);
                    _pad.Bounce(ground);
                    _effects.Bounce(ground);
                    _roll = 360;
                    hold = _bounceSeconds;
                    Boosted?.Invoke(BoostKind.Cloud, flight.CloudMeters - cloud);
                }

                var jet = flight.JetMeters;
                if (flight.TryJet(time))
                {
                    hold = _jetSeconds;
                    _jet.Play(_jetShow);
                    _effects.Jet(_penguin.position);
                    Boosted?.Invoke(BoostKind.Jet, flight.JetMeters - jet);
                }

                if (_pendingFlaps > 0 || bumped != null || hold > 0)
                {
                    var before = leftSeconds;
                    if (bumped != null)
                    {
                        skyGain += Bump(flight, time, bumped);
                        if (bumped.Kind == SkyKind.Bad)
                        {
                            _roll = -360; // 맞으면 뒤로 구른다
                            _animator.Shoot("hurt");
                        }

                        bumped = null;
                        stopped = true;
                    }

                    if (_pendingFlaps > 0)
                    {
                        hold = _flapSeconds;
                        bounce = _flapBounce;
                        _wings.Flap();
                        if (tier == 0)
                        {
                            _animator.Shoot("flap"); // 엎드려 날 때는 날개만 친다
                        }

                        _effects.Flap(_penguin.position);
                        Flapped?.Invoke();
                    }

                    for (; _pendingFlaps > 0; _pendingFlaps--)
                    {
                        flight.Flap(time, _stats.FlapPower(flight.Flaps));
                        _sky.Flap();
                    }

                    path = flight.Path;
                    origin = position;
                    hold = Mathf.Min(hold, Mathf.Max(_hurrySeconds, _longestSeconds - played));
                    var remaining = path.EndTime - time;
                    rate = Math.Max(rate, remaining / Math.Max(hold, before));
                    leftSeconds = (float)Math.Max(0.05, remaining / rate);
                    cruise = Mathf.Max(cruise, CruiseSpeed(path.Range) * vigor);
                    var run = cruise * leftSeconds;
                    scale = run / Math.Max(0.1, path.Range - path.Start.X);
                    rise = RiseScale(scale, path.Peak, run, vigor);
                    pace = ScreenLength(path, scale, rise) / leftSeconds;
                }

                var now = path.StateAt(time);
                var start = path.Start;
                // 축소해서 그리면 높이도 줄어 땅과 어긋나므로, 그 차이를 땅에 닿을 때까지 고르게 메운다.
                var progress = (float)((time - start.Time) / Math.Max(1e-9, path.EndTime - start.Time));
                var gap = (float)(rise * start.Y) - (origin.y - _groundY);
                var previous = position;
                position = origin + new Vector2(
                    (float)(scale * (now.X - start.X)), (float)(rise * (now.Y - start.Y)) + gap * progress);
                // 하늘과 먼 배경은 펭귄이 실제로 움직인 만큼 뒤로 흐른다.
                _scenery.Scroll(previous - position);

                played += Time.deltaTime;
                if (windy && played >= nextGust && leftSeconds > _brakeSeconds)
                {
                    nextGust = played + _gustInterval;
                    gust = 1;
                    _wind.Puff();
                    _effects.Gust();
                    if (!gusted)
                    {
                        gusted = true;
                        Boosted?.Invoke(BoostKind.Wind, windShare * path.Range);
                    }
                }

                gust = Mathf.MoveTowards(gust, 0, Time.deltaTime / _gustFade);
                var gliding = winged && now.VelocityY < 0 && !flight.HasJet;
                _outfit.Glide(gliding);
                if (gliding && !glided)
                {
                    glided = true;
                    Boosted?.Invoke(BoostKind.Wing, glideShare * path.Range);
                }

                var speed = pace * (1 + _gustHaste * gust) * (1 + kick * Mathf.Exp(-played / _burstSeconds))
                    * Mathf.Lerp(1, _brake, _effects.Speed * Mathf.Clamp01(1 - leftSeconds / _brakeSeconds));
                leftSeconds = Mathf.Max(0, leftSeconds - Time.deltaTime * speed / pace);
                var flow = Length(scale * now.VelocityX, rise * now.VelocityY); // 비행 시간 1초에 화면에서 가는 길이. 비행이 길수록 0에 가깝다
                step = Math.Min(speed / Math.Max(double.Epsilon, flow), rate * _maxHaste) * Time.deltaTime;
                var launch = Mathf.Clamp01(played * vigor / (seconds * 0.15f));
                var screenX = Mathf.Lerp(startScreen.x, _flightSpot.x, 1 - Mathf.Pow(1 - launch, 3)); // 처음엔 빠르게 튀어나간다
                ApplyCamera(new Vector2(
                    Mathf.Max(startCamera.x, position.x - screenX),
                    Mathf.Max(Mathf.Lerp(startCamera.y, 0, launch), position.y - topY)));
                bounce = Mathf.MoveTowards(bounce, 0, _flapBounce / _flapSettle * Time.deltaTime);
                _penguin.position = new Vector3(position.x - _camera.x, position.y - _camera.y + bounce, 0) + (Vector3)_effects.Tremble
                    + Vector3.right * (_gustPush * Mathf.Sin(gust * Mathf.PI));
                _balloons.Follow(_effects.Speed);

                var candidates = leftSeconds > _skyQuiet ? _stats.SkyObjectsAt(now.Y) : null;
                bumped = _sky.Step(_penguin.position, _groundY - _camera.y, candidates);

                heading = (float)Math.Atan2(now.VelocityY, now.VelocityX) * Mathf.Rad2Deg;
                angle = Mathf.SmoothDampAngle(angle, heading, ref spinVelocity, _smoothTime);
                spun += 360 * (float)Math.Min(_visualTurns, _spinRate * rate) * Time.deltaTime;
                _penguin.rotation = Quaternion.Euler(0, 0, angle - spun - Roll() + Flail(leftSeconds, now.VelocityY));
                if (tier != _effects.Tier)
                {
                    tier = _effects.Tier;
                    _roll = 360;
                }

                _animator.Play(gliding && leftSeconds > _flailSeconds ? "glide" : Pose(tier, leftSeconds, now.VelocityY));
                _effects.Fly(_penguin.position, position - previous, (position - previous).magnitude / Mathf.Max(1e-4f, Time.deltaTime), cruise,
                    now.VelocityY > 0, leftSeconds);
                Stretch(heading);

                var travelled = Math.Min(slideMeters + now.X, Player.Limit);
                peak = Math.Max(peak, now.Y);
                var height = _stats.HeightZoneIndex(now.Y);
                if (height > zone)
                {
                    zone = height;
                    _effects.CrossZone();
                }

                _scenery.SetZone(height, _stats.HeightZoneArt(height)); // 배경은 지금 높이로 바뀐다(높이 올라갈수록 하늘 → 우주)
                _ground.SetRegion(_stats.DistanceZoneArt(_stats.DistanceZoneIndex(travelled)));
                Progressed?.Invoke(travelled, peak, _spinRate * time, flight.Flaps);
                if (stopped)
                {
                    stopped = false;
                    await Awaitable.WaitForSecondsAsync(_bumpStop, destroyCancellationToken);
                }

                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            _airborne = false;
            _wings.Spread(false);
            _outfit.Glide(false);
            _outfit.Fly(false);
            _outfit.Tuck(true);
            _balloons.Show(0);
            _sky.Clear();
            _wind.Rest();
            _jet.Stop();
            AirborneChanged?.Invoke(false);
            var distance = Math.Max(1, Math.Round(Math.Min(slideMeters + path.Range, Player.Limit)));
            var peakHeight = Math.Round(Math.Min(flight.Peak, Player.Limit));
            var turns = _spinRate > 0 ? Math.Floor(Math.Max(1, Math.Min(_spinRate * path.EndTime, Player.Limit))) : 0;
            var landing = origin.x + (float)(scale * (path.Range - path.Start.X));
            var landmark = Land(landing, distance, out var stand);
            Progressed?.Invoke(distance, peakHeight, turns, flight.Flaps);
            var own = Math.Max(0, path.Range - flight.JetMeters - flight.CloudMeters);
            var boosts = new BoostMeters(windShare * own, glideShare * own, flight.JetMeters, flight.CloudMeters);
            var result = _rewards.CompleteFlight(new FlightReport(distance, peakHeight, turns, _loops, _loopGain, skyGain, _ride.Total, landmark, boosts));
            _landing.Play(stand, _groundY, result.IsBest, landing > _path[_path.Count - 1].x + _crowdRoom ? 2 : 1);
            Finished?.Invoke(result);
        }

        /// <summary>하늘에서 부딪힌 것의 효과를 준다. 돈이면 더 버는 비율을 돌려준다.</summary>
        private double Bump(Flight flight, double time, SkyObject sky)
        {
            SkyHit?.Invoke(sky);
            _effects.Bump(_penguin.position, sky.Kind);
            var push = sky.Power * _stats.FlapPower(0);
            switch (sky.Kind)
            {
                case SkyKind.Up:
                    flight.Push(time, push * _skySideways, push);
                    return 0;
                case SkyKind.Forward:
                    flight.Push(time, push, push * _skySideways);
                    return 0;
                case SkyKind.Money:
                    return sky.Power;
                default:
                    flight.Slow(time, sky.Power);
                    return 0;
            }
        }

        /// <summary>구르는 동안은 웅크린다. 빠르면 엎드려 날고, 느리면 서서 날다가 떨어질 때 발을 구르고, 땅이 가까우면 허둥댄다.</summary>
        private string Pose(int tier, float left, double velocityY)
        {
            if (velocityY < 0 && left < _flailSeconds)
            {
                return "flail";
            }

            if (Mathf.Abs(_roll) > _tuckAngle)
            {
                return "roll";
            }

            return tier > 0 ? "dash" : velocityY < 0 ? "fall" : "fly";
        }

        /// <summary>이번 프레임까지 구른 각도. 한 바퀴를 다 돌면 0이다.</summary>
        private float Roll()
        {
            _roll = Mathf.MoveTowards(_roll, 0, _rollSpeed * Time.deltaTime);
            return -_roll;
        }

        /// <summary>신기록을 기뻐한다. 출발대에 돌아온 뒤에 부른다.</summary>
        public void Cheer() => _idle.Cheer();

        /// <summary>땅에 닿기 직전 허우적거리는 각도. 화면에서 남은 시간(초)으로 정한다.</summary>
        private float Flail(double left, double velocityY) =>
            velocityY < 0 && left < _flailSeconds ? _flailAngle * Mathf.Sin(Time.time * _flailSpeed) : 0;

        /// <summary>올라갈 때는 가는 쪽으로 길쭉하게, 떨어질 때는 납작하게.</summary>
        private void Stretch(float heading)
        {
            var climb = Mathf.Sin(heading * Mathf.Deg2Rad);
            var amount = climb > 0 ? -_riseStretch * climb : -_fallSquash * climb;
            _pop.SetStretch(amount * (0.4f + 0.6f * _effects.Speed));
        }

        /// <summary>높이 1m가 화면 몇 유닛인가. run은 화면에서 앞으로 가는 길이(유닛).</summary>
        private double RiseScale(double scale, double peak, float run, float vigor)
        {
            var top = Math.Max(1, peak);
            return Math.Max(Math.Min(scale, _maxClimb * run / top), Math.Min(_minRise, _minPeak * vigor / top));
        }

        /// <summary>점프대를 떠나는 기세(0~1). 들어설 때보다 느려졌으면 그 비율이고, 루프나 다리에서 떨어지면 가장 약하다.</summary>
        private float Vigor() => _fellFrom != null ? _weakest : Mathf.Clamp((float)_ride.Exit, _weakest, 1);

        /// <summary>
        /// 튀어나가는 순간의 화면 속력이 pace보다 얼마나 빠른가(비율, 느리면 -). 점프대에서 빨라진 만큼 세게 튀어나가고,
        /// 느려졌으면 점프대 끝에서 보이던 속력에서 이어진다.
        /// </summary>
        private float LaunchKick(float pace)
        {
            var plain = _burst * _plainBurst;
            if (_ride.Exit >= 1 && _fellFrom == null)
            {
                return Mathf.Lerp(plain, _burst, (float)(Math.Log(_ride.Exit) / Math.Log(_burstFull)));
            }

            var carried = Mathf.Min(0, _ride.ExitScreenSpeed / pace - 1);
            return Mathf.Lerp(carried, plain, Mathf.InverseLerp(Limp, 1, Vigor()));
        }

        /// <summary>range m를 나는 비행의 화면 속력(유닛/초). 거리가 한 자리 늘 때마다 빨라진다.</summary>
        private float CruiseSpeed(double range)
        {
            var digits = (float)Math.Log10(Math.Max(10, range));
            var reached = Mathf.Clamp01((digits - 1) / (_cruiseDigits - 1));
            return Mathf.Lerp(_cruise.x, _cruise.y, Mathf.Pow(reached, _cruiseCurve))
                + Mathf.Clamp((digits - _cruiseDigits) * _cruiseBeyond.x, 0, _cruiseBeyond.y);
        }

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);

        /// <summary>경로를 화면에 그렸을 때의 길이(유닛).</summary>
        private static float ScreenLength(FlightTrajectory path, double scale, double rise)
        {
            const int Samples = 40;
            var length = 0f;
            var from = path.Start;
            for (var i = 1; i <= Samples; i++)
            {
                var to = path.StateAt(path.Start.Time + (path.EndTime - path.Start.Time) * i / Samples);
                length += (float)Length(scale * (to.X - from.X), rise * (to.Y - from.Y));
                from = to;
            }

            return Mathf.Max(0.1f, length);
        }

        /// <summary>떨어지던 방향 그대로 얼음에 꽂힌다. 그 자리에 기물이 있으면 기물에 꽂히고 이름을 돌려준다. stand는 빠져나와 설 자리.</summary>
        private string Land(float x, double distance, out Vector3 stand)
        {
            _ground.SetRegion(_stats.DistanceZoneArt(_stats.DistanceZoneIndex(distance)));
            ApplyCamera(new Vector2(Mathf.Max(0, x - _flightSpot.x), 0));
            var spot = new Vector2(x, _groundY);
            if (_ground.TryHit(x, out var landmarkSpot, out var landmark))
            {
                spot = landmarkSpot;
            }

            var screen = new Vector3(spot.x - _camera.x, spot.y - (landmark == null ? _holeDrop : 0), 0);
            stand = screen + Vector3.down * (landmark == null ? _standDrop : 0);
            // 머리부터 꽂혀 발만 버둥거린다.
            _penguin.SetPositionAndRotation(
                screen + Vector3.up * (_stuckHeight + (landmark == null ? 0 : _propRise) - Mathf.Lerp(_stickDepth, _deepStick, _effects.Speed)), Quaternion.Euler(0, 0, _stuckAngle));
            _animator.Cut("stuck");
            if (landmark == null)
            {
                _hole.Open(screen, _ground.IsSea, _outfit.Bulk);
            }

            _scenery.ResetSky();
            _splash.Play(screen, _ground.IsSea);
            _pop.SetStretch(0);
            _pop.Play();
            _effects.Land(screen);
            return landmark;
        }

        /// <summary>카메라가 camera만큼 간 것처럼 슬라이드·땅·바다를 반대로 민다.</summary>
        private void ApplyCamera(Vector2 camera)
        {
            _camera = camera;
            _slideRoot.localPosition = new Vector3(-camera.x, -camera.y, 0);
            _groundRoot.localPosition = new Vector3(-camera.x, -camera.y, 0);
            SetWater(camera.x);
            _ground.Follow(camera.x);
            _effects.SetScroll(camera.x);
        }

        /// <summary>땅이 카메라 이동만큼 뒤로 흐르는 동안 바다 무늬도 같이 흐르며 끊기지 않게 이어진다.</summary>
        private void SetWater(float cameraX)
        {
            var local = _water.localPosition;
            local.x = cameraX + Mathf.Repeat(-cameraX, _waterTile) - _waterTile;
            _water.localPosition = local;
        }

        private void Face(Vector3 direction) =>
            _penguin.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }
}
