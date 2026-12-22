using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>발사를 기다리는 펭귄. 숨 쉬고, 가끔 뒤를 돌아보거나 폴짝 뛴다.</summary>
    public sealed class PenguinIdle : MonoBehaviour
    {
        [SerializeField] private PopEffect _pop;
        [Tooltip("돌아볼 때 좌우로 뒤집는 몸")]
        [SerializeField] private Transform _body;
        [SerializeField] private float _breath = 0.035f;
        [SerializeField] private float _breathSpeed = 3.2f;
        [Tooltip("딴짓을 하는 간격(초, 최소~최대)")]
        [SerializeField] private Vector2 _interval = new Vector2(1.6f, 3.4f);
        [SerializeField] private float _lookSeconds = 0.7f;
        [SerializeField] private float _hopHeight = 0.45f;
        [SerializeField] private float _hopSeconds = 0.35f;

        private Vector3 _home;
        private float _wait;
        private float _look;
        private float _hop = float.MaxValue;
        private bool _hopNext;

        /// <summary>home에 서서 기다리기 시작한다.</summary>
        public void Begin(Vector3 home)
        {
            _home = home;
            _look = 0;
            _hop = float.MaxValue;
            Turn(1);
            enabled = true;
        }

        public void End()
        {
            enabled = false;
            Turn(1);
            _pop.SetStretch(0);
        }

        private void Update()
        {
            _pop.SetStretch(_breath * Mathf.Sin(Time.time * _breathSpeed));
            _wait -= Time.deltaTime;
            if (_wait <= 0)
            {
                _wait = Random.Range(_interval.x, _interval.y);
                if (_hopNext)
                {
                    _hop = 0;
                }
                else
                {
                    _look = _lookSeconds;
                }

                _hopNext = !_hopNext;
            }

            _look -= Time.deltaTime;
            Turn(_look > 0 ? -1 : 1);
            _hop += Time.deltaTime;
            var t = Mathf.Clamp01(_hop / _hopSeconds);
            transform.position = _home + Vector3.up * (_hopHeight * 4 * t * (1 - t));
        }

        private void Turn(int side)
        {
            var scale = _body.localScale;
            scale.x = Mathf.Abs(scale.x) * side;
            _body.localScale = scale;
        }
    }
}
