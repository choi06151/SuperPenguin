using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 길 끝에서 튀어나가 땅에 닿을 때까지의 비행. 날갯짓·제트·구름·하늘에서 부딪힌 것을 비행(Flight)에 전하고,
    /// 새로 계산된 경로를 화면에 이어 보여 준다.
    /// </summary>
    public sealed class FlightAct : MonoBehaviour
    {
        [SerializeField] private Transform _penguin;
        [SerializeField] private PenguinGear _gear;
        [SerializeField] private FlightPose _pose;
        [SerializeField] private LaunchTrack _track;
        [SerializeField] private StageScroll _scroll;
        [SerializeField] private Scenery _scenery;
        [SerializeField] private RegionGround _ground;
        [SerializeField] private SkyTraffic _sky;
        [SerializeField] private StageEffects _effects;
        [Tooltip("화면에서의 빠르기와 크기")]
        [SerializeField] private FlightPacing _pacing = new FlightPacing();
        [Tooltip("순풍 돌풍")]
        [SerializeField] private Tailwind _tailwind = new Tailwind();
        [Tooltip("날갯짓으로 비행이 길어져도 남은 재생 시간은 이보다 늘어나지 않는다(초)")]
        [SerializeField] private float _flapSeconds = 5f;
        [Tooltip("제트 분사나 구름 튕기기로 새로 난 길을 적어도 이 시간(초) 동안 보여 준다")]
        [SerializeField] private float _jetSeconds = 2.6f;
        [SerializeField] private float _bounceSeconds = 2f;
        [Tooltip("날갯짓할 때 화면에서 펭귄이 들썩이는 높이(유닛)와 가라앉는 시간(초)")]
        [SerializeField] private float _flapBounce = 0.5f;
        [SerializeField] private float _flapSettle = 0.25f;
        [Tooltip("땅에 닿기까지 이 시간(초)보다 적게 남으면 하늘에서 새로 다가오는 것이 없다")]
        [SerializeField] private float _skyQuiet = 2f;
        [Tooltip("위로 미는 것은 앞으로도, 앞으로 미는 것은 위로도 이 비율만큼 민다")]
        [Range(0, 1)] [SerializeField] private float _skySideways = 0.4f;
        [Tooltip("하늘에서 부딪히는 순간 멈칫하는 시간(초)")]
        [SerializeField] private float _bumpStop = 0.05f;

        private IStageStats _stats;
        private IWorldMap _world;
        private Flight _flight;
        private FlightReplay _replay;
        private SkyObject _bumped; // 이번 프레임에 부딪힌 것
        private Vector2 _startScreen;
        private Vector2 _startOffset;
        private int _pendingFlaps;
        private int _zone;
        private float _bounce; // 날갯짓으로 들썩인 높이
        private double _peak;
        private bool _airborne;
        private bool _gusted; // 순풍과 활공이 늘려 준 거리는 한 비행에 한 번만 알린다
        private bool _glided;

        /// <summary>지금까지 날아간 거리(m), 올라간 최고 높이(m), 돈 바퀴 수, 날갯짓 횟수.</summary>
        public event Action<double, double, double, int> Progressed;

        /// <summary>공중에 떠서 날갯짓할 수 있게 되었다(true) / 땅에 닿았다(false).</summary>
        public event Action<bool> AirborneChanged;

        public event Action Flapped;

        /// <summary>하늘에서 무언가에 부딪혔다.</summary>
        public event Action<SkyObject> SkyHit;

        /// <summary>강화나 구름이 거리를 늘려 주는 순간. 뒤 값은 덕분에 더 가는 거리(m).</summary>
        public event Action<BoostKind, double> Boosted;

        /// <summary>땅에 꽂힌 자리의 x(카메라가 제자리일 때).</summary>
        public float LandingX => _replay.LandingX;

        /// <summary>하늘에서 주운 것이 돈을 늘리는 비율.</summary>
        public double SkyGain { get; private set; }

        /// <summary>날갯짓. 공중에 떠 있을 때만 듣는다. 횟수 제한은 없다.</summary>
        public void Flap()
        {
            if (_airborne)
            {
                _pendingFlaps++;
            }
        }

        /// <summary>땅에 닿을 때까지 난다.</summary>
        public async Awaitable FlyAsync(Flight flight, IStageStats stats, IWorldMap world)
        {
            _flight = flight;
            _stats = stats;
            _world = world;
            TakeOff();
            for (; ; _replay.Next())
            {
                var hold = 0f; // 새로 난 길을 적어도 이만큼은 보여 준다
                if (_replay.IsOver)
                {
                    _replay.StopAtEnd();
                    if (!TryBounce())
                    {
                        break;
                    }

                    hold = _bounceSeconds;
                }

                if (TryJet())
                {
                    hold = _jetSeconds;
                }

                var isStopped = _bumped != null;
                if (_pendingFlaps > 0 || isStopped || hold > 0)
                {
                    ChangePath(hold);
                }

                Move();
                Report();
                if (isStopped)
                {
                    await Awaitable.WaitForSecondsAsync(_bumpStop, destroyCancellationToken);
                }

                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            _airborne = false;
            _gear.Stow();
            _sky.Clear();
            AirborneChanged?.Invoke(false);
        }

        private void TakeOff()
        {
            var vigor = _pacing.Vigor(_track.Run);
            _pose.Begin(_track.ExitAngle, vigor > RampRide.Limp);
            _gear.TakeOff(_track.Run.Balloons);
            _effects.Launch(_penguin.position, vigor);
            _sky.Magnet = (float)_track.Run.Magnet;
            _tailwind.Begin();
            _pendingFlaps = 0;
            _bumped = null;
            _zone = 0;
            _bounce = 0;
            _peak = 0;
            _gusted = false;
            _glided = false;
            SkyGain = 0;
            _airborne = true;
            AirborneChanged?.Invoke(true);
            _startScreen = _penguin.position;
            _startOffset = _scroll.Offset; // 점프대를 지나며 이미 카메라가 움직였을 수 있다
            _replay = new FlightReplay(_pacing, _track.Run, _flight.Path, _startScreen + _startOffset, _scroll.GroundY);
        }

        /// <summary>땅에 닿은 순간 구름이 남아 있으면 튕겨 오른다.</summary>
        private bool TryBounce()
        {
            var before = _flight.CloudMeters;
            if (!_flight.TryBounce())
            {
                return false;
            }

            _replay.TouchGround();
            var ground = new Vector3(_replay.Position.x - _scroll.Offset.x, _scroll.GroundY - _scroll.Offset.y, 0);
            _gear.Bounce(ground);
            _effects.Bounce(ground);
            _pose.Roll();
            Boosted?.Invoke(BoostKind.Cloud, _flight.CloudMeters - before);
            return true;
        }

        /// <summary>떨어지기 시작했으면 제트 팩이 불을 뿜는다.</summary>
        private bool TryJet()
        {
            var before = _flight.JetMeters;
            if (!_flight.TryJet(_replay.Time))
            {
                return false;
            }

            _gear.FireJet();
            _effects.Jet(_penguin.position);
            Boosted?.Invoke(BoostKind.Jet, _flight.JetMeters - before);
            return true;
        }

        /// <summary>부딪힌 것과 밀린 날갯짓을 비행에 전하고 새 경로로 갈아탄다.</summary>
        private void ChangePath(float hold)
        {
            if (_bumped != null)
            {
                Bump(_bumped);
                _bumped = null;
            }

            if (_pendingFlaps > 0)
            {
                hold = _flapSeconds;
                _bounce = _flapBounce;
                _gear.Flap();
                _pose.Flap();
                _effects.Flap(_penguin.position);
                Flapped?.Invoke();
            }

            for (; _pendingFlaps > 0; _pendingFlaps--)
            {
                _flight.Flap(_replay.Time, _stats.FlapPower(_flight.Flaps));
                _sky.Flap();
            }

            _replay.Switch(_flight.Path, hold);
        }

        /// <summary>하늘에서 부딪힌 것의 효과를 준다.</summary>
        private void Bump(SkyObject sky)
        {
            SkyHit?.Invoke(sky);
            _effects.Bump(_penguin.position, sky.Kind);
            var push = sky.Power * _stats.FlapPower(0);
            switch (sky.Kind)
            {
                case SkyKind.Up:
                    _flight.Push(_replay.Time, push * _skySideways, push);
                    break;
                case SkyKind.Forward:
                    _flight.Push(_replay.Time, push, push * _skySideways);
                    break;
                case SkyKind.Money:
                    SkyGain += sky.Power;
                    break;
                default:
                    _flight.Slow(_replay.Time, sky.Power);
                    _pose.Hurt();
                    break;
            }
        }

        /// <summary>한 프레임만큼 난다.</summary>
        private void Move()
        {
            _replay.Step(Time.deltaTime);
            _scenery.Scroll(-_replay.Moved); // 하늘과 먼 배경은 펭귄이 실제로 움직인 만큼 뒤로 흐른다
            BlowTailwind();
            var isGliding = Glide();
            _replay.Wind(Time.deltaTime, _tailwind.Haste, _effects.Speed);
            Follow();
            _bounce = Mathf.MoveTowards(_bounce, 0, _flapBounce / _flapSettle * Time.deltaTime);
            var offset = _scroll.Offset;
            _penguin.position = new Vector3(_replay.Position.x - offset.x, _replay.Position.y - offset.y + _bounce, 0)
                + (Vector3)_effects.Tremble + Vector3.right * _tailwind.Push;
            _gear.TrailBalloons(_effects.Speed);
            var candidates = _replay.Left > _skyQuiet ? _world.SkyObjectsAt(_replay.Now.Y) : null;
            _bumped = _sky.Step(_penguin.position, _scroll.GroundY - offset.y, candidates);
            _pose.Step(_replay.Now, _replay.Left, _track.Run.SpinRate * _replay.Rate, _effects.Tier, isGliding);
            _effects.Fly(_penguin.position, _replay.Moved, _replay.Moved.magnitude / Mathf.Max(1e-4f, Time.deltaTime), _replay.Cruise,
                _replay.Now.VelocityY > 0, _replay.Left);
            _pose.Stretch(_effects.Speed);
        }

        private void BlowTailwind()
        {
            if (_stats.UpgradeLevel("tailwind") > 0 && _tailwind.TryBlow(_replay.Played, !_pacing.IsBraking(_replay.Left)))
            {
                _gear.Puff();
                _effects.Gust();
                if (!_gusted)
                {
                    _gusted = true;
                    Boosted?.Invoke(BoostKind.Wind, _flight.WindShare * _flight.Path.Range);
                }
            }

            _tailwind.Fade(Time.deltaTime);
        }

        /// <summary>날개가 있으면 떨어지는 동안 활공한다. 제트 팩이 남아 있으면 곧 다시 솟구치므로 아직 펴지 않는다.</summary>
        private bool Glide()
        {
            var isGliding = _stats.UpgradeLevel("wing") > 0 && _replay.Now.VelocityY < 0 && !_flight.HasJet;
            _gear.Glide(isGliding);
            if (isGliding && !_glided)
            {
                _glided = true;
                Boosted?.Invoke(BoostKind.Wing, _flight.GlideShare * _flight.Path.Range);
            }

            return isGliding;
        }

        /// <summary>펭귄이 화면의 제자리로 튀어나간 뒤, 그 자리에 머물게 카메라가 따라간다.</summary>
        private void Follow()
        {
            var launch = _replay.Launched;
            var spot = _scroll.FlightSpot;
            var screenX = Mathf.Lerp(_startScreen.x, spot.x, 1 - Mathf.Pow(1 - launch, 3)); // 처음엔 빠르게 튀어나간다
            var topY = Mathf.Max(spot.y, _startScreen.y); // 이 높이를 넘으면 카메라가 따라 올라간다
            _scroll.MoveTo(new Vector2(
                Mathf.Max(_startOffset.x, _replay.Position.x - screenX),
                Mathf.Max(Mathf.Lerp(_startOffset.y, 0, launch), _replay.Position.y - topY)));
        }

        /// <summary>지금 어디쯤인지에 맞춰 배경과 땅을 바꾸고 알린다.</summary>
        private void Report()
        {
            var travelled = Math.Min(_track.Meters + _replay.Now.X, Player.Limit);
            _peak = Math.Max(_peak, _replay.Now.Y);
            var zone = _world.HeightZoneIndex(_replay.Now.Y);
            if (zone > _zone)
            {
                _zone = zone;
                _effects.CrossZone();
            }

            _scenery.SetZone(zone, _world.HeightZoneArt(zone)); // 배경은 지금 높이로 바뀐다(높이 올라갈수록 하늘 → 우주)
            _ground.SetRegion(_world.DistanceZoneArt(_world.DistanceZoneIndex(travelled)));
            Progressed?.Invoke(travelled, _peak, _track.Run.SpinRate * _replay.Time, _flight.Flaps);
        }
    }
}
