using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>카메라 흔들림과 확대/축소. 무대는 카메라가 아니라 배경을 밀어 움직이므로, 여기서는 제자리에서 흔들기만 한다.</summary>
    public sealed class CameraEffects : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [Tooltip("가장 세게 흔들릴 때의 폭(유닛)과 떨림 빠르기")]
        [SerializeField] private float _shakeSize = 0.75f;
        [SerializeField] private float _shakeSpeed = 28f;
        [Tooltip("흔들림이 1초에 줄어드는 양. 가장 센 흔들림이 1이다")]
        [SerializeField] private float _calm = 2.2f;
        [Tooltip("확대/축소가 따라오는 부드러움(초)")]
        [SerializeField] private float _zoomSeconds = 0.45f;

        private Vector3 _home;
        private float _size;
        private float _shake;
        private float _zoom = 1;
        private float _targetZoom = 1;
        private float _zoomVelocity;

        private void Awake()
        {
            _home = _camera.transform.localPosition;
            _size = _camera.orthographicSize;
        }

        /// <summary>strength 0~1. 이미 더 세게 흔들리고 있으면 그대로 둔다.</summary>
        public void Shake(float strength) => _shake = Mathf.Max(_shake, Mathf.Clamp01(strength));

        /// <summary>1보다 크면 멀어지고 작으면 다가온다.</summary>
        public void Zoom(float zoom) => _targetZoom = zoom;

        /// <summary>바로 제자리로. 점들을 재거나 화면 좌표를 바꾸기 전에 부른다.</summary>
        public void ResetView()
        {
            _shake = 0;
            _zoom = _targetZoom = 1;
            _zoomVelocity = 0;
            Apply();
        }

        private void LateUpdate()
        {
            _shake = Mathf.MoveTowards(_shake, 0, _calm * Time.deltaTime);
            _zoom = Mathf.SmoothDamp(_zoom, _targetZoom, ref _zoomVelocity, _zoomSeconds);
            Apply();
        }

        private void Apply()
        {
            var t = Time.time * _shakeSpeed;
            var offset = new Vector3(Mathf.PerlinNoise(t, 0) - 0.5f, Mathf.PerlinNoise(0, t) - 0.5f, 0);
            _camera.transform.localPosition = _home + offset * (2 * _shakeSize * _shake * _shake);
            _camera.orthographicSize = _size * _zoom;
        }
    }
}
