using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>순풍 타기를 사면 따라다니는 바람 구름들. 발사 전에는 옆에 떠 있고, 나는 동안 뒤에서 볼을 부풀렸다가 바람을 확 분다.</summary>
    public sealed class WindBuddy : MonoBehaviour
    {
        [SerializeField] private Transform _penguin;
        [Tooltip("구름마다 부는 바람")]
        [SerializeField] private Flicker[] _winds;
        [Tooltip("한 번 부는 시간(초)과 불 때 구름이 부풀어 앞으로 나오는 정도")]
        [SerializeField] private float _puffSeconds = 0.55f;
        [SerializeField] private float _swell = 0.45f;
        [SerializeField] private float _lunge = 1f;
        [Tooltip("펭귄 기준 자리: 기다릴 때 / 나는 동안")]
        [SerializeField] private Vector2 _restOffset = new Vector2(2.4f, 2.2f);
        [SerializeField] private Vector2 _flyOffset = new Vector2(-3.4f, 0.7f);
        [SerializeField] private float _followSeconds = 0.18f;
        [Tooltip("둥실거리는 높이(유닛)와 빠르기")]
        [SerializeField] private float _bob = 0.15f;
        [SerializeField] private float _bobSpeed = 2.6f;

        private bool _flying;
        private float _puff;
        private bool _visible = true;
        private Vector3 _spot;
        private Vector3 _velocity;

        /// <summary>출발대 옆에서 기다린다.</summary>
        public void Rest()
        {
            _flying = false;
            _puff = 0;
            foreach (var wind in _winds)
            {
                wind.Stop();
            }

            _spot = _penguin.position + (Vector3)_restOffset;
            _velocity = Vector3.zero;
            Place();
        }

        /// <summary>펭귄 뒤로 가서 따라간다.</summary>
        public void Follow() => _flying = true;

        /// <summary>바람을 한 번 확 분다.</summary>
        public void Puff()
        {
            _puff = 1;
            foreach (var wind in _winds)
            {
                wind.Play(_puffSeconds);
            }
        }

        /// <summary>발사 전 화면을 옮겨 펭귄이 안 보일 때는 같이 숨는다.</summary>
        public void SetVisible(bool visible) => _visible = visible;

        private void LateUpdate()
        {
            _puff = Mathf.MoveTowards(_puff, 0, Time.deltaTime / _puffSeconds);
            var offset = _flying ? _flyOffset : _restOffset;
            _spot = Vector3.SmoothDamp(_spot, _penguin.position + (Vector3)offset, ref _velocity, _followSeconds);
            Place();
        }

        private void Place()
        {
            var blow = Mathf.Sin(_puff * Mathf.PI);
            transform.position = _spot + new Vector3(_lunge * blow, _bob * Mathf.Sin(Time.time * _bobSpeed), 0);
            transform.localScale = Vector3.one * (_visible ? 1 + _swell * blow : 0);
        }
    }
}
