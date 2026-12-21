using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>하늘의 구름과 별. 화면을 벗어나면 반대쪽에서 다시 나온다.</summary>
    public sealed class Scenery : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform[] _clouds;
        [SerializeField] private Transform[] _stars;
        [Tooltip("구간 번호별 하늘색")]
        [SerializeField] private Color[] _skyColors;
        [SerializeField] private int _starZone = 3;
        [SerializeField] private Vector2 _area = new Vector2(14, 22);

        public void SetZone(int zone)
        {
            _camera.backgroundColor = Color.Lerp(_camera.backgroundColor,
                _skyColors[Mathf.Clamp(zone, 0, _skyColors.Length - 1)], Time.deltaTime * 6);
            Show(_stars, zone >= _starZone);
            Show(_clouds, zone < _starZone);
        }

        public void ResetSky()
        {
            _camera.backgroundColor = _skyColors[0];
            Show(_stars, false);
            Show(_clouds, true);
        }

        public void Scroll(Vector2 delta)
        {
            Move(_clouds, delta);
            Move(_stars, delta * 0.4f);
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
