using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 한 판의 진행: 출발 준비 → 펀치와 슬라이드(SlideAct) → 비행(FlightAct) → 착지(TouchdownAct). 바깥에서는 이 클래스로만 무대를 움직인다.
    /// 거리와 높이는 연출이 아니라 물리 시뮬레이션 결과다.
    /// </summary>
    public sealed class FlightDirector : MonoBehaviour
    {
        [Header("한 판의 순서")]
        [SerializeField] private LaunchTrack _track;
        [SerializeField] private SlideAct _slideAct;
        [SerializeField] private FlightAct _flightAct;
        [SerializeField] private TouchdownAct _touchdown;
        [SerializeField] private FlightForecaster _forecaster;
        [Header("무대")]
        [SerializeField] private StageScroll _scroll;
        [SerializeField] private EditView _editView;
        [SerializeField] private Scenery _scenery;
        [SerializeField] private RegionGround _ground;
        [SerializeField] private SkyTraffic _sky;
        [SerializeField] private StageEffects _effects;
        [Header("펭귄")]
        [SerializeField] private Transform _penguin;
        [SerializeField] private SpriteFrameAnimator _animator;
        [SerializeField] private PenguinGear _gear;
        [SerializeField] private PenguinIdle _idle;
        [Tooltip("놀러 가면 이 시간(초) 동안 펭귄을 가까이서 보여 준다")]
        [SerializeField] private float _greetSeconds = 1.5f;

        private IStageStats _stats;
        private IRampShape _shape;
        private IWorldMap _world;
        private IRewardReceiver _rewards;
        private bool _flying;
        private bool _landed; // 비행을 마치고 아직 출발대로 돌아오지 않았다
        private bool _visiting; // 다른 펭귄의 무대를 보고 있다
        private int _greeting; // 무대를 바꾸거나 화면을 옮길 때마다 는다. 기다리던 인사를 그만둔다

        /// <inheritdoc cref="FlightAct.Progressed"/>
        public event Action<double, double, double, int> Progressed;

        /// <inheritdoc cref="FlightAct.AirborneChanged"/>
        public event Action<bool> AirborneChanged
        {
            add => _flightAct.AirborneChanged += value;
            remove => _flightAct.AirborneChanged -= value;
        }

        /// <inheritdoc cref="FlightAct.Flapped"/>
        public event Action Flapped
        {
            add => _flightAct.Flapped += value;
            remove => _flightAct.Flapped -= value;
        }

        /// <inheritdoc cref="FlightAct.SkyHit"/>
        public event Action<SkyObject> SkyHit
        {
            add => _flightAct.SkyHit += value;
            remove => _flightAct.SkyHit -= value;
        }

        /// <inheritdoc cref="FlightAct.Boosted"/>
        public event Action<BoostKind, double> Boosted
        {
            add => _flightAct.Boosted += value;
            remove => _flightAct.Boosted -= value;
        }

        /// <inheritdoc cref="SlideAct.Dropped"/>
        public event Action<double> Dropped
        {
            add => _slideAct.Dropped += value;
            remove => _slideAct.Dropped -= value;
        }

        /// <inheritdoc cref="SlideAct.SpanFinished"/>
        public event Action<PieceKind, bool> SpanFinished
        {
            add => _slideAct.SpanFinished += value;
            remove => _slideAct.SpanFinished -= value;
        }

        /// <inheritdoc cref="SlideAct.PartPassed"/>
        public event Action<PartKind, double> PartPassed
        {
            add => _slideAct.PartPassed += value;
            remove => _slideAct.PartPassed -= value;
        }

        /// <summary>착지해서 결과가 나왔다.</summary>
        public event Action<FlightResult> Finished;

        /// <summary>발사하지 않고 결과를 계산하는 곳.</summary>
        public IFlightForecaster Forecaster => _forecaster;

        private void Awake() => _flightAct.Progressed += (distance, height, turns, flaps) => Progressed?.Invoke(distance, height, turns, flaps);

        public void Initialize(IStageStats stats, IRampShape shape, IWorldMap world, IRewardReceiver rewards)
        {
            _world = world;
            _rewards = rewards;
            SetStage(stats, shape);
            ResetStage();
        }

        /// <summary>다른 펭귄의 무대를 그린다. 펭귄을 잠깐 가까이 보여 준 뒤 물러난다.</summary>
        public void Visit(IStageStats stats, IRampShape shape)
        {
            SwitchStage(stats, shape, true);
            GreetAsync();
        }

        /// <summary>내 무대로 돌아온다.</summary>
        public void Return(IStageStats stats, IRampShape shape)
        {
            SwitchStage(stats, shape, false);
            _effects.Arrive();
        }

        /// <summary>날갯짓. 공중에 떠 있을 때만 듣는다. 횟수 제한은 없다.</summary>
        public void Flap() => _flightAct.Flap();

        /// <summary>신기록을 기뻐한다. 출발대에 돌아온 뒤에 부른다.</summary>
        public void Cheer() => _idle.Cheer();

        /// <summary>펭귄을 출발대에 다시 세운다.</summary>
        public void ResetStage()
        {
            _scroll.MoveTo(Vector2.zero); // 점들은 카메라가 제자리일 때 잰다
            _touchdown.Clear();
            _effects.Clear();
            _track.Draw(_stats, _shape.RampSteps);
            _scenery.ResetSky();
            _ground.ResetGround();
            _sky.Clear();
            _track.FindStart();
            _slideAct.Prepare(_stats);
            _gear.Dress(_stats);
            _effects.SetBulk(_gear.Bulk);
            _effects.SetCoinTrail(_stats.UpgradeLevel("gold"));
            StandAtStart();
            _animator.Cut("idle");
            _editView.Apply();
            _penguin.gameObject.SetActive(_editView.IsHome); // 화면을 옮겨 둔 동안은 출발대가 안 보이니 펭귄도 숨긴다
            _gear.SetVisible(_editView.IsHome);
            if (_landed && !_flying)
            {
                _landed = false;
                _effects.Arrive();
            }
        }

        /// <summary>점프대 모양을 만드는 동안 화면을 옮겨 슬라이드 끝과 점프대가 보이게 한다.</summary>
        public void SetEditView(bool editing)
        {
            _editView.SetEditing(editing);
            ResetStage();
            if (editing)
            {
                _editView.FocusRampEnd();
            }
        }

        /// <summary>점프대 조각이 바뀌었다. 다시 그리고, 만드는 중이면 끝 조각이 보이게 카메라를 옮긴다.</summary>
        public void RefreshRamp()
        {
            _track.Draw(_shape.RampSteps);
            if (_editView.IsEditing)
            {
                _editView.FocusRampEnd();
            }
        }

        /// <summary>대기 중(어느 탭이든) 화면을 좌우로 옮긴다. direction은 -1(왼쪽) 또는 1(오른쪽).</summary>
        public void PanEditView(int direction)
        {
            if (_flying)
            {
                return;
            }

            _greeting++;
            _editView.Pan(direction, _visiting); // 놀러 가서는 점프대로 옮기면 만들 때처럼 물러나서 본다
            ResetStage();
            if (_editView.IsEditing)
            {
                _editView.LookAround();
            }

            if (_visiting)
            {
                // 물러나서 보면 출발대도 보이므로, 옮긴 만큼 펭귄도 함께 옮겨 세운다
                _penguin.position = _track.StartPoint;
                _penguin.gameObject.SetActive(true);
                _idle.Begin(_track.StartPoint);
            }
        }

        public async Awaitable LaunchAsync()
        {
            _flying = true;
            _editView.GoHome();
            ResetStage();
            _idle.End();
            await _slideAct.PunchAsync(_stats.PushSpeed);
            _track.Build(_stats);
            await _slideAct.SlideAsync();
            var flight = _track.CreateFlight(_stats);
            await _flightAct.FlyAsync(flight, _stats, _world);
            Land(flight);
            _flying = false;
            _landed = true;
        }

        /// <summary>땅에 꽂고, 날아간 기록을 알려 받은 결과로 마무리한다.</summary>
        private void Land(Flight flight)
        {
            var run = _track.Run;
            var range = flight.Path.Range;
            var distance = Math.Max(1, Math.Round(Math.Min(_track.Meters + range, Player.Limit)));
            var height = Math.Round(Math.Min(flight.Peak, Player.Limit));
            var turns = run.SpinRate > 0 ? Math.Floor(Math.Max(1, Math.Min(run.SpinRate * flight.Path.EndTime, Player.Limit))) : 0;
            var landmark = _touchdown.Land(_flightAct.LandingX, _world.DistanceZoneArt(_world.DistanceZoneIndex(distance)));
            Progressed?.Invoke(distance, height, turns, flight.Flaps);
            var own = Math.Max(0, range - flight.JetMeters - flight.CloudMeters);
            var boosts = new BoostMeters(flight.WindShare * own, flight.GlideShare * own, flight.JetMeters, flight.CloudMeters);
            var result = _rewards.CompleteFlight(
                new FlightReport(distance, height, turns, run.Loops, run.LoopGain, _flightAct.SkyGain, run.Ride.Total, landmark, boosts));
            _touchdown.Recover(result.IsBest, _flightAct.LandingX - _track.End.x);
            Finished?.Invoke(result);
        }

        private void SwitchStage(IStageStats stats, IRampShape shape, bool visiting)
        {
            SetStage(stats, shape);
            _visiting = visiting;
            _editView.GoHome();
            _greeting++;
            ResetStage();
        }

        private void SetStage(IStageStats stats, IRampShape shape)
        {
            _stats = stats;
            _shape = shape;
            _forecaster.SetStage(stats, shape);
        }

        private void StandAtStart()
        {
            _penguin.SetPositionAndRotation(_track.StartPoint, Quaternion.identity);
            _gear.RestWind();
            _idle.Begin(_track.StartPoint);
        }

        private async void GreetAsync()
        {
            _idle.Cheer(); // 손님을 반긴다
            _effects.Portrait(_penguin.position);
            var greeting = _greeting;
            await Awaitable.WaitForSecondsAsync(_greetSeconds);
            if (this != null && greeting == _greeting)
            {
                _effects.StepBack();
            }
        }
    }
}
