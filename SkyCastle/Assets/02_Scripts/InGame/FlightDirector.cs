using System;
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
        [SerializeField] private Scenery _scenery;
        [SerializeField] private Transform _slideRoot;
        [SerializeField] private Transform _groundRoot;
        [SerializeField] private GameObject _splash;
        [SerializeField] private float _walkSeconds = 1.8f;
        [SerializeField] private float _walkDistance = 1.8f;
        [SerializeField] private float _slideSeconds = 1.3f;
        [Tooltip("비행 중 펭귄이 머무는 화면 위치")]
        [SerializeField] private Vector2 _flightSpot = new Vector2(0, 2);
        [SerializeField] private float _groundY = -2.9f;

        private IStageStats _stats;
        private IRewardReceiver _rewards;
        private int _slideStart;

        /// <summary>비행 중 지금까지 날아간 거리.</summary>
        public event Action<double> Progressed;
        public event Action<FlightResult> Finished;

        public void Initialize(IStageStats stats, IRewardReceiver rewards)
        {
            _stats = stats;
            _rewards = rewards;
            ResetStage();
        }

        /// <summary>펭귄을 출발대에 다시 세운다.</summary>
        public void ResetStage()
        {
            _slideRoot.localPosition = Vector3.zero;
            _groundRoot.localPosition = Vector3.zero;
            _splash.SetActive(false);
            _slide.Show(_stats.UpgradeLevel("length"));
            _scenery.ResetSky();
            var start = WalkStart();
            _slideStart = SlideStart(start.x + _walkDistance);
            _penguin.SetPositionAndRotation(start, Quaternion.identity);
            _animator.Play("idle");
        }

        public async Awaitable LaunchAsync()
        {
            var distance = _stats.FlightDistance;
            ResetStage();
            await WalkAsync();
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

        private async Awaitable SlideAsync()
        {
            _animator.Play("slide");
            var last = _slide.PointCount - 1;
            for (var t = 0f; t < 1; t += Time.deltaTime / _slideSeconds)
            {
                var index = Mathf.Lerp(_slideStart, last, t * t); // 점점 빨라진다
                var i = Mathf.Min((int)index, last - 1);
                var from = _slide.Point(i);
                var to = _slide.Point(i + 1);
                _penguin.position = Vector3.Lerp(from, to, index - i);
                Face(to - from);
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
        }

        private async Awaitable FlyAsync(long distance)
        {
            _animator.Play("fly");
            var digits = Mathf.Log10(Mathf.Max(10, distance));
            var seconds = Mathf.Min(7, 2 + 0.33f * digits);
            var height = 1.5f + 2.2f * digits;
            var start = _penguin.position;
            var landing = new Vector3(0.5f, _groundY, 0);
            var previous = Vector2.zero;
            for (var t = 0f; t < 1; t += Time.deltaTime / seconds)
            {
                // 지면은 아래로 멀어졌다가 다시 올라오고, 슬라이드는 뒤로 지나간다.
                var altitude = Mathf.Sin(Mathf.PI * t) * height;
                var offset = new Vector2(-t * 8 * digits, -altitude);
                _slideRoot.localPosition = offset;
                _groundRoot.localPosition = new Vector3(0, offset.y, 0);
                _scenery.Scroll(offset - previous);
                previous = offset;

                var spot = t < 0.75f
                    ? Vector3.Lerp(start, _flightSpot, Mathf.SmoothStep(0, 1, t * 3))
                    : Vector3.Lerp(_flightSpot, landing, Mathf.SmoothStep(0, 1, (t - 0.75f) * 4));
                _penguin.position = spot;
                _penguin.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(35, -40, t));

                var travelled = Math.Pow(distance, 1 - (1 - t) * (1 - t));
                _scenery.SetZone(_stats.ZoneIndex(travelled));
                Progressed?.Invoke(travelled);
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }

            _groundRoot.localPosition = Vector3.zero;
            _penguin.SetPositionAndRotation(landing, Quaternion.identity);
            _animator.Play("land");
            _scenery.ResetSky();
            _splash.transform.position = landing;
            _splash.SetActive(true);
            Progressed?.Invoke(distance);
        }

        private void Face(Vector3 direction) =>
            _penguin.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }
}
