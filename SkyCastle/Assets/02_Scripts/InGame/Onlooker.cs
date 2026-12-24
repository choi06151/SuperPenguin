using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>펭귄이 땅에 꽂히면 뒤뚱뒤뚱 구경하러 오는 꼬마 펭귄.</summary>
    public sealed class Onlooker : MonoBehaviour
    {
        [SerializeField] private SpriteFrameAnimator _animator;
        [Tooltip("걸어오는 시간(초)과 그동안 뒤뚱거리는 횟수, 폭(유닛), 각도")]
        [SerializeField] private float _walkSeconds = 0.85f;
        [SerializeField] private int _steps = 6;
        [SerializeField] private float _stepHeight = 0.16f;
        [SerializeField] private float _waddle = 11f;
        [Tooltip("놀라거나 신나서 뛰는 높이(유닛)와 시간(초)")]
        [SerializeField] private float _hopHeight = 0.6f;
        [SerializeField] private float _hopSeconds = 0.32f;

        private Vector3 _from;
        private Vector3 _to;
        private float _time;
        private float _hop;
        private int _hops;
        private bool _arrived;

        /// <summary>from에서 to까지 걸어온다. 펭귄은 to보다 centerX 쪽에 있다.</summary>
        public void Come(Vector3 from, Vector3 to, float centerX, float delay)
        {
            _from = from;
            _to = to;
            _time = -delay;
            _hops = 0;
            _hop = _hopSeconds;
            _arrived = false;
            var size = Mathf.Abs(transform.localScale.y);
            transform.localScale = new Vector3(centerX < to.x ? -size : size, size, 1);
            transform.SetPositionAndRotation(from, Quaternion.identity);
            gameObject.SetActive(true);
            _animator.Cut("tap");
        }

        /// <summary>hops번 폴짝폴짝 뛴다.</summary>
        public void Hop(int hops)
        {
            _hops = hops;
            _hop = _hopSeconds;
        }

        public void Hide() => gameObject.SetActive(false);

        private void Update()
        {
            _time += Time.deltaTime;
            var t = Mathf.Clamp01(_time / _walkSeconds);
            if (t >= 1 && !_arrived)
            {
                _arrived = true;
                _animator.Cut("idle");
            }

            _hop += Time.deltaTime;
            if (_hop >= _hopSeconds && _hops > 0)
            {
                _hops--;
                _hop = 0;
                _animator.Shoot("cheer");
            }

            var step = Mathf.Sin(t * _steps * Mathf.PI); // 다 걸으면 0
            var h = Mathf.Clamp01(_hop / _hopSeconds);
            transform.position = Vector3.Lerp(_from, _to, t) + Vector3.up * (Mathf.Abs(step) * _stepHeight + _hopHeight * 4 * h * (1 - h));
            transform.rotation = Quaternion.Euler(0, 0, step * _waddle);
        }
    }
}
