using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>카메라의 거리·위치·흔들림. 무대는 카메라가 아니라 배경을 밀어 움직이므로, 카메라는 제자리 근처에서만 움직인다. 어떤 구도를 잡을지는 CameraWork가 정한다.</summary>
    public sealed class CameraEffects : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [Tooltip("가장 세게 흔들릴 때의 폭(유닛)과 떨림 빠르기")]
        [SerializeField] private float _shakeSize = 0.75f;
        [SerializeField] private float _shakeSpeed = 28f;
        [Tooltip("흔들림이 1초에 줄어드는 양. 가장 센 흔들림이 1이다")]
        [SerializeField] private float _calm = 2.2f;
        [Tooltip("한순간 멀어지거나 다가온 것이 돌아오는 빠르기")]
        [SerializeField] private float _kickCalm = 5f;
        [Tooltip("가장 멀 때의 배율. 이보다 멀면 바다와 배경의 끝이 보인다")]
        [SerializeField] private float _farthest = 1.6f;
        [Tooltip("화면 아래와 왼쪽이 넘으면 안 되는 자리(유닛). 땅 그림의 아래 끝과 발사대의 왼쪽 끝이다")]
        [SerializeField] private float _bottom = -11.4f;
        [SerializeField] private float _left = -6.4f;

        private Vector3 _home;
        private float _size;
        private float _shake;
        private float _kick = 1;
        private float _zoom = 1;
        private float _targetZoom = 1;
        private float _zoomVelocity;
        private Vector2 _center;
        private Vector2 _targetCenter;
        private Vector2 _centerVelocity;
        private float _seconds = 0.45f;
        private float _scrolled;

        private void Awake()
        {
            _home = _camera.transform.localPosition;
            _size = _camera.orthographicSize;
        }

        /// <summary>strength 0~1. 이미 더 세게 흔들리고 있으면 그대로 둔다.</summary>
        public void Shake(float strength) => _shake = Mathf.Max(_shake, Mathf.Clamp01(strength));

        /// <summary>한순간 확 멀어지거나(1보다 크게) 다가왔다가 돌아온다.</summary>
        public void Kick(float zoom) => _kick = Mathf.Abs(zoom - 1) > Mathf.Abs(_kick - 1) ? zoom : _kick;

        /// <summary>shot의 구도로 옮겨 간다. subject는 지금 펭귄의 자리.</summary>
        public void Frame(CameraShot shot, Vector2 subject)
        {
            _targetZoom = shot.Zoom;
            _targetCenter = Vector2.Lerp(_home, subject + Vector2.up * (_size * shot.Zoom * shot.Drop), shot.Follow);
            _seconds = shot.Seconds;
        }

        /// <summary>화면 배율이 zoom일 때 화면 아래에서 ratio(0~1)만큼 올라간 곳의 높이와, 화면의 가로 길이(유닛).</summary>
        public Vector2 Measure(float zoom, float ratio)
        {
            var half = _size * zoom;
            return new Vector2(half * 2 * _camera.aspect, Mathf.Max(_home.y, _bottom + half) - half + half * 2 * ratio);
        }

        public float Farthest => _farthest;

        /// <summary>무대가 왼쪽으로 밀려난 거리. 발사대가 멀어진 만큼 왼쪽을 더 보여 줄 수 있다.</summary>
        public void SetScroll(float scrolled) => _scrolled = scrolled;

        /// <summary>바로 제자리로. 점들을 재거나 화면 좌표를 바꾸기 전에 부른다.</summary>
        public void ResetView()
        {
            _shake = 0;
            _kick = _zoom = _targetZoom = 1;
            _zoomVelocity = 0;
            _center = _targetCenter = _home;
            _centerVelocity = Vector2.zero;
            Apply();
        }

        private void LateUpdate()
        {
            _shake = Mathf.MoveTowards(_shake, 0, _calm * Time.deltaTime);
            _kick = Mathf.Lerp(1, _kick, Mathf.Exp(-_kickCalm * Time.deltaTime));
            _zoom = Mathf.SmoothDamp(_zoom, _targetZoom, ref _zoomVelocity, _seconds);
            _center = Vector2.SmoothDamp(_center, _targetCenter, ref _centerVelocity, _seconds);
            Apply();
        }

        private void Apply()
        {
            var half = _size * Mathf.Min(_zoom * _kick, _farthest);
            var t = Time.time * _shakeSpeed;
            var offset = new Vector2(Mathf.PerlinNoise(t, 0) - 0.5f, Mathf.PerlinNoise(0, t) - 0.5f);
            // 가까이서 볼 때는 같은 폭이 더 크게 보이므로 화면 크기에 맞춰 줄인다.
            var spot = _center + offset * (2 * _shakeSize * _shake * _shake * half / _size);
            var left = _left - _scrolled + half * _camera.aspect;
            _camera.transform.localPosition = new Vector3(
                half > _size ? Mathf.Max(spot.x, left) : spot.x, Mathf.Max(spot.y, _bottom + half), _home.z);
            _camera.orthographicSize = half;
        }
    }
}
