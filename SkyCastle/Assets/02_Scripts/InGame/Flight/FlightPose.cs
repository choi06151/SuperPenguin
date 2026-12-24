using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>나는 동안 펭귄의 몸짓: 가는 쪽으로 기울기, 구르기, 빙글빙글 돌기, 허둥대기, 늘고 줄기.</summary>
    public sealed class FlightPose : MonoBehaviour
    {
        [SerializeField] private Transform _penguin;
        [SerializeField] private SpriteFrameAnimator _animator;
        [SerializeField] private PopEffect _pop;
        [Tooltip("비행 중 회전·위치가 따라오는 부드러움(초)")]
        [SerializeField] private float _smoothTime = 0.3f;
        [Tooltip("공중에서 눈에 보이는 회전은 이보다 빠르지 않다(초당 바퀴). 돈으로 세는 바퀴 수는 그대로다")]
        [SerializeField] private float _visualTurns = 3f;
        [Tooltip("한 바퀴 구르는 빠르기(초당 각도). 튀어나갈 때, 속도 단계가 오를 때, 나쁜 것에 부딪힐 때 구른다")]
        [SerializeField] private float _rollSpeed = 900f;
        [Tooltip("구르는 각도가 이만큼(도) 남을 때까지 웅크리고 있다가 몸을 편다")]
        [SerializeField] private float _tuckAngle = 70f;
        [Tooltip("올라갈 때 길쭉해지고 떨어질 때 납작해지는 정도")]
        [SerializeField] private float _riseStretch = 0.2f;
        [SerializeField] private float _fallSquash = 0.14f;
        [Tooltip("땅에 닿기 전 허우적거리는 시간(초), 각도, 빠르기")]
        [SerializeField] private float _flailSeconds = 1.1f;
        [SerializeField] private float _flailAngle = 15f;
        [SerializeField] private float _flailSpeed = 36f;

        private float _roll; // 남은 구르기 각도
        private float _angle;
        private float _spinVelocity;
        private float _heading;
        private float _spun;
        private int _tier;

        /// <summary>exitAngle(도) 방향으로 튀어나간다. 힘없이 나가면 구르지도 못한다.</summary>
        public void Begin(float exitAngle, bool strong)
        {
            _animator.Play("fly");
            _roll = strong ? 360 : 0;
            _angle = Mathf.DeltaAngle(0, exitAngle);
            _heading = _angle;
            _spinVelocity = 0;
            _spun = 0;
            _tier = 0;
        }

        /// <summary>앞으로 한 바퀴 구른다.</summary>
        public void Roll() => _roll = 360;

        /// <summary>나쁜 것에 맞아 뒤로 구른다.</summary>
        public void Hurt()
        {
            _roll = -360;
            _animator.Shoot("hurt");
        }

        /// <summary>날갯짓. 엎드려 날 때는 날개만 친다.</summary>
        public void Flap()
        {
            if (_tier == 0)
            {
                _animator.Shoot("flap");
            }
        }

        /// <summary>now로 날아가는 자세를 잡는다. left는 땅에 닿기까지 남은 시간(초), turns는 초당 바퀴 수, tier는 속도 단계.</summary>
        public void Step(FlightState now, float left, double turns, int tier, bool gliding)
        {
            var flailing = now.VelocityY < 0 && left < _flailSeconds;
            _heading = (float)Math.Atan2(now.VelocityY, now.VelocityX) * Mathf.Rad2Deg;
            _angle = Mathf.SmoothDampAngle(_angle, _heading, ref _spinVelocity, _smoothTime);
            _spun += 360 * (float)Math.Min(_visualTurns, turns) * Time.deltaTime;
            _roll = Mathf.MoveTowards(_roll, 0, _rollSpeed * Time.deltaTime);
            var flail = flailing ? _flailAngle * Mathf.Sin(Time.time * _flailSpeed) : 0;
            _penguin.rotation = Quaternion.Euler(0, 0, _angle - _spun + _roll + flail);
            if (_tier != tier)
            {
                _tier = tier;
                _roll = 360;
            }

            _animator.Play(gliding && left > _flailSeconds ? "glide" : flailing ? "flail" : ClipOf(now.VelocityY));
        }

        /// <summary>올라갈 때는 가는 쪽으로 길쭉하게, 떨어질 때는 납작하게. speed는 화면에서 얼마나 빠른가(0~1).</summary>
        public void Stretch(float speed)
        {
            var climb = Mathf.Sin(_heading * Mathf.Deg2Rad);
            var amount = climb > 0 ? -_riseStretch * climb : -_fallSquash * climb;
            _pop.SetStretch(amount * (0.4f + 0.6f * speed));
        }

        /// <summary>구르는 동안은 웅크린다. 빠르면 엎드려 날고, 느리면 서서 날다가 떨어질 때 발을 구른다.</summary>
        private string ClipOf(double velocityY)
        {
            if (Mathf.Abs(_roll) > _tuckAngle)
            {
                return "roll";
            }

            return _tier > 0 ? "dash" : velocityY < 0 ? "fall" : "fly";
        }
    }
}
