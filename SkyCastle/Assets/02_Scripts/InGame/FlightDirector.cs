using System;
using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>한 판의 연출: 걷기 → 슬라이드 → 비행 → 착지. 거리는 시작할 때 정해진다.</summary>
    public sealed class FlightDirector : MonoBehaviour
    {
        [SerializeField] private Transform _penguin;
        [SerializeField] private SpriteFrameAnimator _animator;
        [SerializeField] private SlideView _slide;
        [SerializeField] private RampView _ramp;
        [SerializeField] private Scenery _scenery;
        [SerializeField] private Transform _slideRoot;
        [SerializeField] private Transform _groundRoot;
        [Tooltip("땅 뒤에 깔린 가로로 이어지는 바다. 땅이 지나간 자리를 채운다")]
        [SerializeField] private Transform _water;
        [Tooltip("바다 그림 한 장의 가로 길이(유닛)")]
        [SerializeField] private float _waterTile = 12f;
        [SerializeField] private GameObject _splash;
        [SerializeField] private float _walkSeconds = 1.8f;
        [SerializeField] private float _walkDistance = 1.8f;
        [Tooltip("슬라이드 중력 가속도 (유닛/초²)")]
        [SerializeField] private float _gravity = 9.8f;
        [Tooltip("슬라이드 마찰 (0~1). 클수록 느리다")]
        [Range(0, 0.9f)] [SerializeField] private float _friction = 0.2f;
        [Tooltip("출발할 때 처음 속력")]
        [SerializeField] private float _pushSpeed = 1.5f;
        [Tooltip("비행 중 회전·위치가 따라오는 부드러움(초)")]
        [SerializeField] private float _smoothTime = 0.3f;
        [Tooltip("비행 중 펭귄이 머무는 화면 위치")]
        [SerializeField] private Vector2 _flightSpot = new Vector2(0, 2);
        [SerializeField] private float _groundY = -2.9f;
        [Tooltip("점프대 모양을 만들 때 화면이 오른쪽으로 옮겨 가는 거리. 슬라이드 끝과 점프대가 보이게 한다")]
        [SerializeField] private float _editShift = 3.5f;
        [Tooltip("오르막에서 이 속력 밑으로는 떨어지지 않고 기어 올라간다")]
        [SerializeField] private float _minSpeed = 0.5f;

        private IStageStats _stats;
        private IRewardReceiver _rewards;
        private IRampShape _shape;
        private readonly List<Vector3> _path = new List<Vector3>();
        private int _artEnd;
        private bool _editing;
        private Vector2 _camera;
        private int _slideStart;
        private float _exitAngle;

        /// <summary>비행 중 지금까지 날아간 거리.</summary>
        public event Action<double> Progressed;
        public event Action<FlightResult> Finished;

        public void Initialize(IStageStats stats, IRewardReceiver rewards, IRampShape shape)
        {
            _stats = stats;
            _rewards = rewards;
            _shape = shape;
            ResetStage();
        }

        /// <summary>펭귄을 출발대에 다시 세운다.</summary>
        public void ResetStage()
        {
            ApplyCamera(Vector2.zero); // 점들은 카메라가 제자리일 때 잰다
            _splash.SetActive(false);
            _slide.Show(_stats.UpgradeLevel("length"));
            _ramp.Draw(_shape.RampAngles);
            _scenery.ResetSky();
            var start = WalkStart();
            _slideStart = SlideStart(start.x + _walkDistance);
            _penguin.SetPositionAndRotation(start, Quaternion.identity);
            _animator.Play("idle");
            ApplyCamera(_editing ? new Vector2(_editShift, 0) : Vector2.zero);
            _penguin.gameObject.SetActive(!_editing);
        }

        /// <summary>점프대 모양을 만드는 동안 화면을 옮겨 슬라이드 끝과 점프대가 보이게 한다.</summary>
        public void SetEditView(bool editing)
        {
            _editing = editing;
            ResetStage();
        }

        /// <summary>점프대 조각이 바뀌었다. 다시 그린다.</summary>
        public void RefreshRamp() => _ramp.Draw(_shape.RampAngles);

        public async Awaitable LaunchAsync()
        {
            var distance = _stats.FlightDistance;
            _editing = false;
            ResetStage();
            await WalkAsync();
            BuildPath();
            distance = (long)Math.Max(1, Math.Round(distance * RampRatio()));
            await SlideAsync();
            await FlyAsync(distance);
            Finished?.Invoke(_rewards.CompleteFlight(distance));
        }

        private Vector3 WalkStart()
        {
            var first = _slide.Point(0);
            return new Vector3(Mathf.Max(first.x, -4.6f), first.y, 0);
        }

        /// <summary>걷기를 끝내고 미끄러지기 시작하는 점.</summary>
        private int SlideStart(float x)
        {
            var index = 1;
            while (index < _slide.PointCount - 2 && _slide.Point(index).x < x)
            {
                index++;
            }

            return index;
        }

        private async Awaitable WalkAsync()
        {
            _animator.Play("walk");
            var from = _penguin.position;
            var to = _slide.Point(_slideStart);
            for (var t = 0f; t < 1; t += Time.deltaTime / _walkSeconds)
            {
                _penguin.position = Vector3.Lerp(from, to, t);
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
        }

        /// <summary>슬라이드(걷기 끝 지점부터)와 점프대를 이은 길. 카메라가 제자리일 때의 좌표다.</summary>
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

        /// <summary>높이 y에서의 속력. 출발 높이보다 내려온 만큼 에너지 보존으로 빨라지고, 올라가면 느려진다. 마찰은 에너지를 깎는다.</summary>
        private float Speed(float y)
        {
            var energy = _pushSpeed * _pushSpeed + 2 * _gravity * (1 - _friction) * (_path[0].y - y);
            return Mathf.Max(_minSpeed, Mathf.Sqrt(Mathf.Max(0, energy)));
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

        /// <summary>점프대 조각 때문에 날아가는 거리가 몇 배가 되는가. 슬라이드 끝에서 튀어나갈 때와 점프대 끝에서 튀어나갈 때를 같은 물리로 비교한다.</summary>
        private double RampRatio()
        {
            if (_ramp.Count == 0)
            {
                return 1;
            }

            var end = _path.Count - 1;
            return RampPhysics.Ratio(
                Speed(_path[_artEnd].y), SegmentAngle(_artEnd), _path[_artEnd].y - _groundY,
                Speed(_path[end].y), SegmentAngle(end), _path[end].y - _groundY, _gravity);
        }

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
            while (segment < last)
            {
                var from = _path[segment];
                var to = _path[segment + 1];
                var length = Vector3.Distance(from, to);
                along += Speed(Mathf.Lerp(from.y, to.y, length > 0 ? along / length : 0)) * Time.deltaTime;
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
                _penguin.position = new Vector3(point.x - camera.x, point.y - camera.y, 0);
                Face(to - from);
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            var finish = _path[last];
            var finishCamera = FollowCamera(last, finish);
            ApplyCamera(finishCamera);
            _penguin.position = new Vector3(finish.x - finishCamera.x, finish.y - finishCamera.y, 0);
            _exitAngle = SegmentAngle(last);
        }

        private async Awaitable FlyAsync(long distance)
        {
            _animator.Play("fly");
            var digits = Mathf.Log10(Mathf.Max(10, distance));
            var seconds = Mathf.Min(7, 2 + 0.33f * digits);
            var height = 1.5f + 2.2f * digits;
            var landing = new Vector3(0.5f, _groundY, 0);
            var startScreen = _penguin.position;
            var startCamera = _camera; // 점프대를 지나며 이미 카메라가 움직였을 수 있다
            var startWorld = new Vector3(startScreen.x + startCamera.x, startScreen.y + startCamera.y, 0);
            var topY = Mathf.Max(_flightSpot.y, startScreen.y); // 이 높이를 넘으면 카메라가 따라 올라간다
            var previousSky = Vector2.zero;
            // 포물선: 중력 g로 시간 T 동안 올라갔다 내려오면 꼭대기 높이 h = gT²/8, 처음 수직 속도 4h/T.
            var launchVy = 4 * height / seconds;
            var runX = 8 * digits;
            var spinVelocity = 0f;
            var angle = _exitAngle > 180 ? _exitAngle - 360 : _exitAngle;
            for (var t = 0f; t < 1; t += Time.deltaTime / seconds)
            {
                // 펭귄은 세계 좌표에서 실제로 날아가고, 발사대와 땅은 제자리에 있다.
                // 화면 끝에 닿으면 카메라가 따라가서 발사대가 뒤로 밀려난다.
                var altitude = 4 * height * t * (1 - t);
                var worldX = runX * t; // 날기 시작한 곳에서 간 거리
                var rise = (landing.y - startWorld.y) * t + altitude;
                var absoluteX = startWorld.x + worldX;
                var absoluteY = startWorld.y + rise;

                var launch = Mathf.Clamp01(t / 0.15f);
                var screenX = Mathf.Lerp(startScreen.x, _flightSpot.x, 1 - Mathf.Pow(1 - launch, 3)); // 처음엔 빠르게 튀어나간다
                if (t > 0.8f)
                {
                    screenX = Mathf.Lerp(_flightSpot.x, landing.x, Mathf.SmoothStep(0, 1, (t - 0.8f) * 5));
                }

                var cameraX = Mathf.Max(startCamera.x, absoluteX - screenX);
                var cameraY = Mathf.Max(startCamera.y, absoluteY - topY);
                ApplyCamera(new Vector2(cameraX, cameraY));
                _penguin.position = new Vector3(screenX, absoluteY - cameraY, 0);

                // 하늘과 먼 배경은 펭귄이 실제로 움직인 만큼 뒤로 흐른다.
                var sky = new Vector2(-worldX, -rise);
                _scenery.Scroll(sky - previousSky);
                previousSky = sky;

                var velocityY = launchVy * (1 - 2 * t) + (landing.y - startWorld.y) / seconds;
                var heading = Mathf.Atan2(velocityY, runX / seconds) * Mathf.Rad2Deg;
                angle = Mathf.SmoothDampAngle(angle, heading, ref spinVelocity, _smoothTime);
                _penguin.rotation = Quaternion.Euler(0, 0, angle);

                var travelled = Math.Pow(distance, 1 - (1 - t) * (1 - t));
                _scenery.SetZone(_stats.ZoneIndex(travelled));
                Progressed?.Invoke(travelled);
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            _groundRoot.localPosition = new Vector3(_groundRoot.localPosition.x, 0, 0); // 해안선은 뒤로 지나간 채로 둔다
            _penguin.SetPositionAndRotation(landing, Quaternion.identity);
            _animator.Play("land");
            _scenery.ResetSky();
            _splash.transform.position = landing;
            _splash.SetActive(true);
            Progressed?.Invoke(distance);
        }

        /// <summary>카메라가 camera만큼 간 것처럼 슬라이드·땅·바다를 반대로 민다.</summary>
        private void ApplyCamera(Vector2 camera)
        {
            _camera = camera;
            _slideRoot.localPosition = new Vector3(-camera.x, -camera.y, 0);
            _groundRoot.localPosition = new Vector3(-camera.x, -camera.y, 0);
            SetWater(camera.x);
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
