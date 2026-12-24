using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SkyCastle.InGame
{
    /// <summary>가끔 화면 밖에서 날아와 바다에 풍덩 빠지는 펭귄. 올라갈 때는 의젓하고 떨어질 때는 허둥댄다.</summary>
    public sealed class DivingPenguin : MonoBehaviour
    {
        [SerializeField] private SpriteFrameAnimator _animator;
        [SerializeField] private GameObject _body;
        [SerializeField] private SplashEffect _splash;
        [Tooltip("날아드는 자리와 물에 빠지는 자리(월드), 가장 높이 올라가는 높이")]
        [SerializeField] private Vector2 _from = new Vector2(-6.8f, 2f);
        [SerializeField] private Vector2 _to = new Vector2(4.3f, -8.4f);
        [SerializeField] private float _top = 8.4f;
        [Tooltip("빠지는 자리가 좌우로 달라지는 폭")]
        [SerializeField] private float _spread = 0.6f;
        [SerializeField] private float _seconds = 2.6f;
        [Tooltip("첫 펭귄까지의 시간, 다음 펭귄까지의 시간(초, 최소~최대)")]
        [SerializeField] private float _firstWait = 1.2f;
        [SerializeField] private Vector2 _interval = new Vector2(3f, 6f);
        [Tooltip("떨어지며 뒤뚱거리는 각도와 빠르기")]
        [SerializeField] private float _wobble = 16f;
        [SerializeField] private float _wobbleSpeed = 9f;

        private float _wait;
        private float _time;
        private float _rise; // 처음 솟는 속력
        private float _gravity;
        private float _endX;
        private bool _flying;

        /// <summary>물에 빠졌다.</summary>
        public event Action Splashed;

        private void Awake()
        {
            _wait = _firstWait;
            _body.SetActive(false);
        }

        private void Update()
        {
            if (_flying)
            {
                Fly();
                return;
            }

            _wait -= Time.deltaTime;
            if (_wait <= 0)
            {
                Launch();
            }
        }

        private void Launch()
        {
            // 꼭대기까지 솟는 거리와 떨어지는 거리로, 정한 시간에 딱 도착하는 중력을 구한다
            var up = Mathf.Sqrt(2 * (_top - _from.y));
            var down = Mathf.Sqrt(2 * (_top - _to.y));
            var root = (up + down) / _seconds;
            _gravity = root * root;
            _rise = up * root;
            _endX = _to.x + Random.Range(-_spread, _spread);
            _time = 0;
            _flying = true;
            _splash.gameObject.SetActive(false);
            Place();
            _body.SetActive(true);
            _animator.Cut("glide");
        }

        private void Fly()
        {
            _time += Time.deltaTime;
            if (_time < _seconds)
            {
                Place();
                return;
            }

            _flying = false;
            _wait = Random.Range(_interval.x, _interval.y);
            _body.SetActive(false);
            _splash.transform.position = new Vector3(_endX, _to.y, 0);
            _splash.gameObject.SetActive(true);
            Splashed?.Invoke();
        }

        private void Place()
        {
            var speedX = (_endX - _from.x) / _seconds;
            var speedY = _rise - _gravity * _time;
            transform.position = new Vector3(_from.x + speedX * _time, _from.y + _rise * _time - _gravity * _time * _time / 2, 0);
            if (speedY > 0)
            {
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(speedY, speedX) * Mathf.Rad2Deg);
                return;
            }

            _animator.Play("flail");
            transform.rotation = Quaternion.Euler(0, 0, _wobble * Mathf.Sin(_time * _wobbleSpeed));
        }
    }
}
