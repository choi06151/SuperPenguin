using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>높이 구간마다 뒤에 크게 떠 있는 것(해·열기구·지구·달·은하…). 올라가면 위에서 내려오고, 떨어지면 아래에서 올라온다.</summary>
    public sealed class ZoneBackdrop : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _current;
        [Tooltip("물러나는 앞 구간의 배경물")]
        [SerializeField] private SpriteRenderer _previous;
        [Tooltip("구간 그림 번호 순서")]
        [SerializeField] private ZoneArt[] _zones;
        [Tooltip("구간이 바뀔 때 화면 밖까지의 거리(유닛)와 걸리는 시간(초)")]
        [SerializeField] private float _travel = 17f;
        [SerializeField] private float _seconds = 0.7f;
        [Tooltip("펭귄이 움직인 거리에 비해 뒤로 흐르는 비율. 아주 멀리 있어 천천히 흐른다")]
        [SerializeField] private float _parallax = 0.008f;
        [SerializeField] private float _bob = 0.12f;
        [SerializeField] private float _bobSpeed = 1.1f;

        private int _zone;
        private int _art;
        private float _time;
        private int _direction = 1;
        private float _drift;
        private Vector3 _leaving;

        public void ResetZone()
        {
            _zone = 0;
            _art = 0;
            _time = _seconds;
            _drift = 0;
            Apply(_current, _zones[0]);
            _previous.enabled = false;
            Place();
        }

        /// <summary>zone은 구간 번호(오르내림을 가린다), art는 그 구간에 쓰는 그림 번호.</summary>
        public void SetZone(int zone, int art)
        {
            if (zone == _zone)
            {
                return;
            }

            _direction = zone > _zone ? 1 : -1;
            _leaving = _current.transform.localPosition;
            Apply(_previous, _zones[_art]);
            _previous.enabled = true;
            _zone = zone;
            _art = Mathf.Clamp(art, 0, _zones.Length - 1);
            _time = 0;
            _drift = 0;
            Apply(_current, _zones[_art]);
            Place();
        }

        public void Scroll(float deltaX) => _drift += deltaX * _parallax;

        private void Update()
        {
            _time += Time.deltaTime;
            Place();
        }

        private void Place()
        {
            var t = Mathf.Clamp01(_time / _seconds);
            var eased = 1 - (1 - t) * (1 - t) * (1 - t);
            var bob = Vector3.up * (_bob * Mathf.Sin(Time.time * _bobSpeed));
            var enter = Vector3.up * (_direction * _travel * (1 - eased));
            _current.transform.localPosition = (Vector3)_zones[_art].Position + Vector3.right * _drift + enter + bob;
            if (_previous.enabled)
            {
                _previous.transform.localPosition = _leaving + Vector3.down * (_direction * _travel * eased);
                _previous.enabled = t < 1;
            }
        }

        private static void Apply(SpriteRenderer target, ZoneArt art)
        {
            target.sprite = art.Sprite;
            target.transform.localScale = new Vector3(art.Scale, art.Scale, 1);
        }
    }
}
