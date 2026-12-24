using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>하늘의 구름과 별. 화면을 벗어나면 반대쪽에서 다시 나온다. 먼 구름은 천천히 흘러 깊이가 보인다.</summary>
    public sealed class Scenery : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform[] _clouds;
        [Tooltip("작고 흐린 먼 구름")]
        [SerializeField] private Transform[] _farClouds;
        [SerializeField] private Transform[] _stars;
        [SerializeField] private ZoneBackdrop _backdrop;
        [Tooltip("구간 그림 번호별 하늘색")]
        [SerializeField] private Color[] _skyColors;
        [Tooltip("구간 그림 번호별로 하늘에 흘러가는 것")]
        [SerializeField] private SkyDecor[] _decors;
        [SerializeField] private Vector2 _area = new Vector2(16, 26);
        [Tooltip("가만히 있어도 바람에 흐르는 빠르기(유닛/초)와 먼 구름이 따라오는 비율")]
        [SerializeField] private float _wind = 0.35f;
        [SerializeField] private float _farRatio = 0.4f;
        [Tooltip("별이 반짝이는 폭과 빠르기")]
        [SerializeField] private float _twinkle = 0.35f;
        [SerializeField] private float _twinkleSpeed = 3f;

        private float _size;

        /// <summary>zone은 높이 구간 번호, art는 그 구간에 쓰는 그림 번호.</summary>
        public void SetZone(int zone, int art)
        {
            _camera.backgroundColor = Color.Lerp(_camera.backgroundColor,
                _skyColors[Mathf.Clamp(art, 0, _skyColors.Length - 1)], Time.deltaTime * 6);
            _backdrop.SetZone(zone, art);
            Decorate(_decors[Mathf.Clamp(art, 0, _decors.Length - 1)]);
        }

        public void ResetSky()
        {
            _camera.backgroundColor = _skyColors[0];
            _backdrop.ResetZone();
            Decorate(SkyDecor.Clouds);
        }

        private void Decorate(SkyDecor decor)
        {
            Show(_stars, decor == SkyDecor.Stars);
            Show(_clouds, decor == SkyDecor.Clouds);
            Show(_farClouds, decor == SkyDecor.Clouds);
        }

        public void Scroll(Vector2 delta)
        {
            _backdrop.Scroll(delta.x);
            Move(_clouds, delta);
            Move(_farClouds, delta * _farRatio);
            Move(_stars, delta * 0.4f);
        }

        private void Awake() => _size = _camera.orthographicSize;

        private void Update()
        {
            var wind = Vector2.left * (_wind * Time.deltaTime);
            Move(_clouds, wind);
            Move(_farClouds, wind * _farRatio);
            for (var i = 0; i < _stars.Length; i++)
            {
                if (_stars[i].gameObject.activeSelf)
                {
                    _stars[i].localScale = Vector3.one * (1 + _twinkle * Mathf.Sin(Time.time * _twinkleSpeed + i * 1.7f));
                }
            }
        }

        /// <summary>화면을 벗어난 것은 반대쪽으로 보낸다. 카메라가 멀어지면 다니는 넓이도 그만큼 넓어진다.</summary>
        private void Move(Transform[] items, Vector2 delta)
        {
            var area = _area * Mathf.Max(1, _camera.orthographicSize / _size);
            var corner = (Vector2)_camera.transform.position - area / 2;
            foreach (var item in items)
            {
                var position = item.localPosition + (Vector3)delta;
                position.x = corner.x + Mathf.Repeat(position.x - corner.x, area.x);
                position.y = corner.y + Mathf.Repeat(position.y - corner.y, area.y);
                item.localPosition = position;
            }
        }

        private static void Show(Transform[] items, bool visible)
        {
            foreach (var item in items)
            {
                item.gameObject.SetActive(visible);
            }
        }
    }
}
