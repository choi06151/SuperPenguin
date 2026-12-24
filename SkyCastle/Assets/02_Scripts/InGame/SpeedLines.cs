using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>빠를 때 화면 위아래 가장자리를 스쳐 가는 속도선. 펭귄이 있는 가운데는 비워 둔다.</summary>
    public sealed class SpeedLines : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private SpriteRenderer[] _lines;
        [Tooltip("선이 흐르는 빠르기(유닛/초, 느릴 때~빠를 때)와 가장 진할 때의 투명도")]
        [SerializeField] private Vector2 _flow = new Vector2(18f, 42f);
        [SerializeField] private float _maxAlpha = 0.75f;
        [Tooltip("선의 길이 배율(느릴 때~빠를 때)과 가장 빠를 때의 굵기 배율")]
        [SerializeField] private Vector2 _length = new Vector2(0.6f, 3.2f);
        [SerializeField] private float _thickness = 1.6f;
        [Tooltip("선이 다니는 넓이(화면 가운데 기준 반폭)와 펭귄 둘레에 비워 두는 폭(유닛)")]
        [SerializeField] private Vector2 _area = new Vector2(8f, 10f);
        [SerializeField] private float _clear = 2.2f;

        private Vector2[] _spots;
        private float _size;
        private float _speed;
        private float _shown;
        private Vector2 _direction = Vector2.right;
        private float _centerY;
        private Color _color = Color.white;

        /// <summary>속도 단계에 맞춰 선 색을 바꾼다.</summary>
        public void Tint(Color color) => _color = color;

        /// <summary>speed 0~1. 0이면 천천히 사라진다.</summary>
        public void Show(float speed, Vector2 direction, float centerY)
        {
            _speed = speed;
            _centerY = centerY;
            if (direction.sqrMagnitude > 1e-6f)
            {
                _direction = direction.normalized;
            }
        }

        public void Clear()
        {
            _speed = _shown = 0;
            _color = Color.white;
            SetAlpha(0);
        }

        private void Awake()
        {
            _size = _camera.orthographicSize;
            _spots = new Vector2[_lines.Length];
            for (var i = 0; i < _spots.Length; i++)
            {
                _spots[i] = new Vector2(Random.Range(-_area.x, _area.x), RandomSide());
            }

            SetAlpha(0);
        }

        private void Update()
        {
            _shown = Mathf.MoveTowards(_shown, _speed, 2.5f * Time.deltaTime);
            if (_shown <= 0)
            {
                return;
            }

            SetAlpha(_shown * _maxAlpha);
            var view = _camera.transform.position; // 카메라가 멀어지거나 움직여도 화면에서는 같은 자리에 보인다
            var scale = _camera.orthographicSize / _size;
            transform.position = new Vector3(view.x, view.y, 0);
            transform.localScale = new Vector3(scale, scale, 1);
            var center = new Vector3(0, (_centerY - view.y) / scale, 0);
            var step = Mathf.Lerp(_flow.x, _flow.y, _shown) * Time.deltaTime;
            var rotation = Quaternion.Euler(0, 0, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            for (var i = 0; i < _lines.Length; i++)
            {
                _spots[i].x -= step * (0.7f + 0.6f * i / _lines.Length); // 선마다 조금씩 다르게
                if (_spots[i].x < -_area.x)
                {
                    _spots[i] = new Vector2(_area.x + Random.Range(0, 4f), RandomSide());
                }

                _lines[i].transform.SetLocalPositionAndRotation(
                    center + rotation * _spots[i], rotation);
                _lines[i].transform.localScale = new Vector3(Mathf.Lerp(_length.x, _length.y, _shown), Mathf.Lerp(1, _thickness, _shown), 1);
            }
        }

        private float RandomSide() => Random.Range(_clear, _area.y) * (Random.value < 0.5f ? -1 : 1);

        private void SetAlpha(float alpha)
        {
            foreach (var line in _lines)
            {
                line.enabled = alpha > 0.01f;
                line.color = new Color(_color.r, _color.g, _color.b, alpha);
            }
        }
    }
}
