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
        [SerializeField] private GameObject _splash;
        [SerializeField] private PunchMachine _punch;
        [SerializeField] private PenguinOutfit _outfit;
        [SerializeField] private WingFlapper _wings;
        [SerializeField] private SkyTraffic _sky;
        [SerializeField] private StageEffects _effects;
        [SerializeField] private PenguinIdle _idle;
        [SerializeField] private PopEffect _pop;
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
        [Tooltip("점프대 끝 조각이 화면 중앙에서 오른쪽으로 이만큼 떨어진 곳에 오게 한다")]
        [SerializeField] private float _editMargin = 3f;
        [Tooltip("화면에서 슬라이드를 타는 속력은 이 값까지는 그대로, 넘으면 로그로 눌러 보여 준다. 실제 속력은 몇만 m/s까지 커져서 그대로는 안 보인다")]
        [SerializeField] private float _visualKnee = 7f;
        [SerializeField] private float _visualLog = 2.5f;
        [Tooltip("땅에 꽂힐 때 펭귄이 얼음 속으로 박히는 깊이(유닛)")]
        [SerializeField] private float _stickDepth = 0.25f;
        [Tooltip("스프링을 밟고 트랙 위로 뛰어오르는 높이(유닛)와 시간(초)")]
        [SerializeField] private float _hopHeight = 2.2f;
        [SerializeField] private float _hopSeconds = 0.45f;
        [Tooltip("발끝에서 몸 가운데까지의 높이(유닛). 공중제비의 축이다")]
        [SerializeField] private float _bodyCenter = 0.45f;
        [Tooltip("공중에서 눈에 보이는 회전은 이보다 빠르지 않다(초당 바퀴). 돈으로 세는 바퀴 수는 그대로다")]
        [SerializeField] private float _visualTurns = 3f;
        [Tooltip("날갯짓으로 비행이 길어져도 남은 재생 시간은 이보다 늘어나지 않는다(초)")]
        [SerializeField] private float _flapSeconds = 5f;
        [Tooltip("날갯짓으로 멀어진 뒤 남은 길을 화면에서 이 길이(유닛) 안으로 줄여 보여 준다")]
        [SerializeField] private float _flapRun = 60f;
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
        [Tooltip("오르막에서 이 속력 밑으로는 떨어지지 않고 기어 올라간다")]
        [SerializeField] private float _minSpeed = 0.5f;
        [Header("움직임 연출")]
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

        private IStageStats _stats;
        private IRewardReceiver _rewards;
        private IRampShape _shape;
        private readonly List<Vector3> _path = new List<Vector3>();
        private readonly List<float> _speeds = new List<float>();
        private readonly List<PartPass> _passes = new List<PartPass>();
        private IReadOnlyList<RampStep> _steps;
        private int _loops;
        private double _loopGain;
        private bool _loopFailed;
        private bool _airborne;
        private int _pendingFlaps;
        private double _lift;
        private double _spinRate;
        private float _hopTime;
        private int _artEnd;
        private bool _editing;
        private bool _flying;
        private float _push;
        private Vector2 _camera;
        private Vector2 _editCamera;
        private int _slideStart;
        private float _exitAngle;

        /// <summary>비행 중 지금까지 날아간 거리(m), 올라간 최고 높이(m), 돈 바퀴 수, 날갯짓 횟수.</summary>
        public event Action<double, double, double, int> Progressed;
        /// <summary>공중에 떠서 날갯짓할 수 있게 되었다(true) / 땅에 닿았다(false).</summary>
        public event Action<bool> AirborneChanged;
        public event Action Flapped;
        /// <summary>360도 루프를 돌았다(true) / 속력이 모자라 떨어졌다(false).</summary>
        public event Action<bool> LoopFinished;
        /// <summary>하늘에서 무언가에 부딪혔다.</summary>
        public event Action<SkyObject> SkyHit;
        /// <summary>슬라이드를 타다가 파츠를 지나갔다.</summary>
        public event Action<PartKind> PartPassed;
        public event Action<FlightResult> Finished;

        public void Initialize(IStageStats stats, IRewardReceiver rewards, IRampShape shape)
        {
            _stats = stats;
            _rewards = rewards;
            _shape = shape;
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
            _splash.SetActive(false);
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
            _wings.Spread(false);
            _penguin.SetPositionAndRotation(start, Quaternion.identity);
            _idle.Begin(start);
            _animator.Play("idle");
            ApplyCamera(_editCamera);
            _penguin.gameObject.SetActive(!_editing && _editCamera.x <= 0.01f); // 화면을 옮겨 둔 동안은 출발대가 안 보이니 펭귄도 숨긴다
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

        /// <summary>
        /// 지금 점프대로, 또는 끝에 pieceId 조각을 하나 더 붙이고 발사하면 어디까지 가는지 미리 계산한다. 화면은 바뀌지 않는다.
        /// </summary>
        public FlightForecast Forecast(string pieceId = null)
        {
            var camera = _camera;
            ApplyCamera(Vector2.zero);
            DrawRamp(pieceId == null ? _shape.RampSteps : _shape.RampStepsWith(pieceId));
            _push = (float)_stats.PushSpeed;
            BuildPath();
            BuildSpeeds();
            var flight = CreateFlight();
            var distance = _path[_path.Count - 1].x - _path[0].x + flight.Path.Range;
            DrawRamp(_shape.RampSteps);
            ApplyCamera(camera);
            return new FlightForecast(Math.Min(distance, Player.Limit), Math.Min(flight.Peak, Player.Limit), _loopFailed);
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

            _editCamera.x = Mathf.Clamp(_editCamera.x + direction * _panStep, 0, MaxEditX());
            ResetStage();
        }

        /// <summary>카메라가 제자리(0,0)일 때의 점프대 맨 끝 좌표. 조각이 없으면 슬라이드 끝.</summary>
        private Vector3 RampEndWorld()
        {
            var end = _ramp.Count > 0 ? _ramp.Point(_ramp.Count - 1) : _slide.Point(_slide.PointCount - 1);
            return end + new Vector3(_camera.x, _camera.y, 0);
        }

        private float MaxEditX() => Mathf.Max(_editShift, RampEndWorld().x - _editMargin);

        /// <summary>끝 조각이 화면 오른쪽에서 _editMargin 안쪽에 오도록 카메라를 맞춘다. 높이도 끝 조각을 따라간다.</summary>
        private void FocusRampEnd()
        {
            var end = RampEndWorld();
            var slideEnd = _slide.Point(_slide.PointCount - 1) + new Vector3(_camera.x, _camera.y, 0);
            _editCamera = new Vector2(Mathf.Max(_editShift, end.x - _editMargin), Mathf.Max(-1, end.y - slideEnd.y));
            ApplyCamera(_editCamera);
        }

        public async Awaitable LaunchAsync()
        {
            _editing = false;
            _flying = true;
            _editCamera = Vector2.zero;
            ResetStage();
            _idle.End();
            _push = (float)_stats.PushSpeed;
            await PunchAsync();
            BuildPath();
            BuildSpeeds();
            await SlideAsync();
            await FlyAsync(CreateFlight(), _path[_path.Count - 1].x - _path[0].x);
            _flying = false;
        }

        /// <summary>길 끝의 속력·각도·높이로 비행을 시작한다. 루프에서 떨어지면 그 자리에서 힘없이 떨어진다.</summary>
        private Flight CreateFlight()
        {
            var end = _path.Count - 1;
            var angle = _loopFailed ? 0 : SegmentAngle(end) * Mathf.Deg2Rad;
            var speed = _loopFailed ? _minSpeed : (_speeds[end] + _stats.LaunchBoost) * _stats.LaunchMultiplier;
            var lift = _loopFailed ? 0 : speed * _lift;
            var launch = new FlightState(0, 0, Math.Max(0, _path[end].y - _groundY),
                speed * Math.Cos(angle), speed * Math.Sin(angle) + lift);
            return new Flight(launch, _gravity, _stats.Physics);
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
            _pop.SetStretch(-_fallSquash); // 맞기 전에 움찔한다
            await Awaitable.WaitForSecondsAsync(_punchDelay, destroyCancellationToken);
            _punch.Strike(_push);
            while (!_punch.Hit)
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            _pop.SetStretch(0);
            _pop.Play();
            _effects.Punch(_penguin.position + Vector3.up * _bodyCenter, _punch.Power(_push));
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
        /// 길의 점마다 속력을 구한다. 내려온 만큼 에너지 보존으로 빨라지고 올라가면 느려지며, 마찰은 에너지를 깎는다.
        /// 파츠는 지나가는 자리에서 작동하므로 붙인 순서와 자리에 따라 결과가 달라진다.
        /// </summary>
        private void BuildSpeeds()
        {
            FindPasses();
            _speeds.Clear();
            _spinRate = 0;
            var lift = 1.0;
            var energy = (double)_push * _push;
            var next = 0;
            var piece = 0;
            _loops = 0;
            _loopGain = 0;
            _loopFailed = false;
            for (var i = 0; i < _path.Count; i++)
            {
                if (i > 0)
                {
                    energy += 2 * _gravity * (1 - _friction) * (_path[i - 1].y - _path[i].y);
                }

                while (next < _passes.Count && _passes[next].Index == i)
                {
                    var pass = _passes[next++];
                    energy = Math.Max(energy, _minSpeed * _minSpeed);
                    switch (pass.Kind)
                    {
                        case PartKind.Speed:
                            energy *= (1 + pass.Effect) * (1 + pass.Effect);
                            break;
                        case PartKind.Spring:
                            lift *= 1 + pass.Effect;
                            break;
                        case PartKind.Spin:
                            _spinRate += pass.Effect * Math.Sqrt(energy);
                            break;
                    }
                }

                _speeds.Add(Mathf.Max(_minSpeed, (float)Math.Sqrt(Math.Max(0, energy))));
                if (FallsFromLoop(i, energy))
                {
                    _loopFailed = true;
                    _path.RemoveRange(i + 1, _path.Count - i - 1);
                    _passes.RemoveRange(next, _passes.Count - next);
                    break;
                }

                for (; piece < _steps.Count && _artEnd + 1 + _ramp.PieceEnd(piece) == i; piece++)
                {
                    var step = _steps[piece];
                    energy *= (1 + step.SpeedGain) * (1 + step.SpeedGain);
                    lift += step.LiftGain;
                    if (step.MoneyGain > 0)
                    {
                        _loops++;
                        _loopGain += step.MoneyGain;
                        energy *= 1 - _stats.LoopLoss;
                    }
                }
            }

            _lift = lift - 1;
        }

        /// <summary>
        /// 루프를 도는 동안 원심력이 중력을 못 이기면 길에서 떨어진다: v² + g × r × (원 안쪽 방향의 위쪽 성분) 이 0보다 작을 때.
        /// 꼭대기에서는 v²이 g × r보다 커야 한다.
        /// </summary>
        private bool FallsFromLoop(int index, double energy)
        {
            var point = index - _artEnd - 1;
            foreach (var loop in _ramp.Loops)
            {
                if (point <= loop.Start || point > loop.End)
                {
                    continue;
                }

                var direction = (_path[index] - _path[index - 1]).normalized;
                if (energy < _minSpeed * _minSpeed || energy + _gravity * loop.Radius * direction.x < 0)
                {
                    return true;
                }
            }

            return false;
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

                var boost = part.Slot.OnRamp && part.Slot.Index < _steps.Count ? 1 + _steps[part.Slot.Index].PartGain : 1;
                _passes.Add(new PartPass(part, _stats.PartKindOf(part.Id), _stats.PartEffect(part.Id) * boost, index));
            }

            _passes.Sort((a, b) => a.Index.CompareTo(b.Index));
        }

        /// <summary>segment까지 오는 동안 지나간 파츠를 작동시킨다.</summary>
        private int TriggerParts(int next, int segment)
        {
            while (next < _passes.Count && _passes[next].Index <= segment)
            {
                var pass = _passes[next++];
                pass.View.Trigger(pass.Kind);
                if (pass.Kind == PartKind.Spring)
                {
                    _hopTime = 0;
                }

                PartPassed?.Invoke(pass.Kind);
            }

            return next;
        }

        /// <summary>스프링을 밟고 뛰어오른 높이. 앞으로 한 바퀴 돌며 다시 트랙에 내려온다.</summary>
        private float Hop(out float spin)
        {
            _hopTime += Time.deltaTime;
            var t = Mathf.Clamp01(_hopTime / _hopSeconds);
            spin = -360 * Mathf.SmoothStep(0, 1, t);
            return _hopHeight * 4 * t * (1 - t);
        }

        private float SegmentAngle(int index)
        {
            for (var i = index; i > 0; i--)
            {
                var direction = _path[i] - _path[i - 1];
                if (direction.sqrMagnitude > 1e-6f)
                {
                    return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                }
            }

            return 0;
        }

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
            var loops = 0;
            _hopTime = _hopSeconds;
            while (segment < last)
            {
                var from = _path[segment];
                var to = _path[segment + 1];
                var length = Vector3.Distance(from, to);
                var speed = VisualSpeed(Mathf.Lerp(_speeds[segment], _speeds[segment + 1], length > 0 ? along / length : 0));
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
                if (loops < _loops && segment > _artEnd + 1 + _ramp.Loops[loops].End)
                {
                    loops++;
                    LoopFinished?.Invoke(true);
                }

                var hop = Hop(out var spin);
                _penguin.position = new Vector3(point.x - camera.x, point.y - camera.y + hop, 0);
                _effects.Slide(_penguin.position, to - from, speed, _hopTime >= _hopSeconds);
                Face(to - from);
                var center = _penguin.up * _bodyCenter;
                _penguin.Rotate(0, 0, spin);
                _penguin.position += center - _penguin.up * _bodyCenter; // 발끝이 아니라 몸 가운데를 축으로 돈다
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            TriggerParts(next, last);
            if (loops < _loops || _loopFailed)
            {
                LoopFinished?.Invoke(!_loopFailed);
            }

            var finish = _path[last];
            var finishCamera = FollowCamera(last, finish);
            ApplyCamera(finishCamera);
            _penguin.position = new Vector3(finish.x - finishCamera.x, finish.y - finishCamera.y + Hop(out _), 0);
            _exitAngle = SegmentAngle(last);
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
            _effects.Launch(_penguin.position);
            _pendingFlaps = 0;
            _airborne = true;
            AirborneChanged?.Invoke(true);
            var path = flight.Path;
            var range = (float)Math.Max(0.1, path.Range);
            var seconds = Mathf.Clamp((float)Math.Min(path.EndTime, 2 + Math.Log10(1 + path.EndTime)), 1.5f, 8f);
            var rate = Math.Max(0.01, path.EndTime) / seconds; // 화면 1초에 흐르는 비행 시간
            var scale = 8 * Mathf.Log10(Mathf.Max(10f, range)) / range; // 1m가 화면 몇 유닛인가
            var rise = RiseScale(scale, path.Peak);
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
            for (var time = 0.0; time < path.EndTime; time += rate * Time.deltaTime)
            {
                if (_pendingFlaps > 0 || bumped != null)
                {
                    var before = (path.EndTime - time) / rate;
                    if (bumped != null)
                    {
                        skyGain += Bump(flight, time, bumped);
                        bumped = null;
                        stopped = true;
                    }

                    if (_pendingFlaps > 0)
                    {
                        bounce = _flapBounce;
                        _wings.Flap();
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
                    var remaining = path.EndTime - time;
                    rate = Math.Max(rate, remaining / Math.Max(_flapSeconds, before));
                    scale = Mathf.Min(scale, _flapRun / (float)Math.Max(0.1, path.Range - path.Start.X));
                    rise = RiseScale(scale, path.Peak);
                }

                var now = path.StateAt(time);
                var start = path.Start;
                // 축소해서 그리면 높이도 줄어 땅과 어긋나므로, 그 차이를 땅에 닿을 때까지 고르게 메운다.
                var progress = (float)((time - start.Time) / Math.Max(1e-9, path.EndTime - start.Time));
                var gap = rise * (float)start.Y - (origin.y - _groundY);
                var previous = position;
                position = origin + new Vector2(
                    scale * (float)(now.X - start.X), rise * (float)(now.Y - start.Y) + gap * progress);
                // 하늘과 먼 배경은 펭귄이 실제로 움직인 만큼 뒤로 흐른다.
                _scenery.Scroll(previous - position);

                played += Time.deltaTime;
                var launch = Mathf.Clamp01(played / (seconds * 0.15f));
                var screenX = Mathf.Lerp(startScreen.x, _flightSpot.x, 1 - Mathf.Pow(1 - launch, 3)); // 처음엔 빠르게 튀어나간다
                ApplyCamera(new Vector2(
                    Mathf.Max(startCamera.x, position.x - screenX),
                    Mathf.Max(Mathf.Lerp(startCamera.y, 0, launch), position.y - topY)));
                bounce = Mathf.MoveTowards(bounce, 0, _flapBounce / _flapSettle * Time.deltaTime);
                _penguin.position = new Vector3(position.x - _camera.x, position.y - _camera.y + bounce, 0);

                var candidates = (path.EndTime - time) / rate > _skyQuiet ? _stats.SkyObjectsAt(now.Y) : null;
                bumped = _sky.Step(_penguin.position, _groundY - _camera.y, candidates);

                heading = Mathf.Atan2((float)now.VelocityY, (float)now.VelocityX) * Mathf.Rad2Deg;
                angle = Mathf.SmoothDampAngle(angle, heading, ref spinVelocity, _smoothTime);
                spun += 360 * Mathf.Min(_visualTurns, (float)(_spinRate * rate)) * Time.deltaTime;
                _penguin.rotation = Quaternion.Euler(0, 0, angle - spun + Flail((path.EndTime - time) / rate, now.VelocityY));
                _effects.Fly(_penguin.position, position - previous, (position - previous).magnitude / Mathf.Max(1e-4f, Time.deltaTime));
                Stretch(heading);

                var travelled = Math.Min(slideMeters + now.X, Player.Limit);
                peak = Math.Max(peak, now.Y);
                _scenery.SetZone(_stats.HeightZoneIndex(now.Y)); // 배경은 지금 높이로 바뀐다(높이 올라갈수록 하늘 → 우주)
                _ground.SetRegion(_stats.DistanceZoneIndex(travelled));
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
            _sky.Clear();
            AirborneChanged?.Invoke(false);
            var distance = (long)Math.Max(1, Math.Round(Math.Min(slideMeters + path.Range, Player.Limit)));
            var height = (long)Math.Round(Math.Min(flight.Peak, Player.Limit));
            var turns = _spinRate > 0 ? (long)Math.Max(1, Math.Min(_spinRate * path.EndTime, Player.Limit)) : 0;
            var landmark = Land(origin.x + scale * (float)(path.Range - path.Start.X), heading, distance);
            Progressed?.Invoke(distance, height, turns, flight.Flaps);
            Finished?.Invoke(_rewards.CompleteFlight(new FlightReport(distance, height, turns, _loops, _loopGain, skyGain, landmark)));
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

        /// <summary>높이 1m가 화면 몇 유닛인가.</summary>
        private float RiseScale(float scale, double peak) =>
            Mathf.Max(scale, Mathf.Min(_minRise, _minPeak / (float)Math.Max(1, peak)));

        /// <summary>떨어지던 방향 그대로 얼음에 꽂힌다. 그 자리에 기물이 있으면 기물에 꽂히고 이름을 돌려준다.</summary>
        private string Land(float x, float heading, long distance)
        {
            _ground.SetRegion(_stats.DistanceZoneIndex(distance));
            ApplyCamera(new Vector2(Mathf.Max(0, x - _flightSpot.x), 0));
            var spot = new Vector2(x, _groundY);
            if (_ground.TryHit(x, out var landmarkSpot, out var landmark))
            {
                spot = landmarkSpot;
            }

            var screen = new Vector3(spot.x - _camera.x, spot.y, 0);
            _penguin.SetPositionAndRotation(
                screen + Vector3.down * Mathf.Lerp(_stickDepth, _deepStick, _effects.Speed), Quaternion.Euler(0, 0, Mathf.Min(heading, -15f)));
            _scenery.ResetSky();
            _splash.transform.position = screen;
            _splash.SetActive(true);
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
