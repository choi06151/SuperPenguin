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
        [Tooltip("구간 번호별 하늘색")]
        [SerializeField] private Color[] _skyColors;
        [SerializeField] private int _starZone = 3;
        [SerializeField] private Vector2 _area = new Vector2(16, 26);
        [Tooltip("가만히 있어도 바람에 흐르는 빠르기(유닛/초)와 먼 구름이 따라오는 비율")]
        [SerializeField] private float _wind = 0.35f;
        [SerializeField] private float _farRatio = 0.4f;
        [Tooltip("별이 반짝이는 폭과 빠르기")]
        [SerializeField] private float _twinkle = 0.35f;
        [SerializeField] private float _twinkleSpeed = 3f;

        public void SetZone(int zone)
        {
            _camera.backgroundColor = Color.Lerp(_camera.backgroundColor,
                _skyColors[Mathf.Clamp(zone, 0, _skyColors.Length - 1)], Time.deltaTime * 6);
            Show(_stars, zone >= _starZone);
            Show(_clouds, zone < _starZone);
            Show(_farClouds, zone < _starZone);
        }

        public void ResetSky()
        {
            _camera.backgroundColor = _skyColors[0];
            Show(_stars, false);
            Show(_clouds, true);
            Show(_farClouds, true);
        }

        public void Scroll(Vector2 delta)
        {
            Move(_clouds, delta);
            Move(_farClouds, delta * _farRatio);
            Move(_stars, delta * 0.4f);
        }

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

        private void Move(Transform[] items, Vector2 delta)
        {
            foreach (var item in items)
            {
                var position = item.localPosition + (Vector3)delta;
                position.x = Mathf.Repeat(position.x + _area.x / 2, _area.x) - _area.x / 2;
                position.y = Mathf.Repeat(position.y + _area.y / 2, _area.y) - _area.y / 2;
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
