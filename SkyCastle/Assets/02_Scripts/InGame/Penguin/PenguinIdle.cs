using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>발사를 기다리는 펭귄. 숨 쉬고, 가끔 하품하거나 발을 구르거나 뒤를 돌아보거나 폴짝 뛴다. 누르면 반응하고, 펀치 기계가 움직이면 불안해한다.</summary>
    public sealed class PenguinIdle : MonoBehaviour
    {
        [SerializeField] private PopEffect _pop;
        [SerializeField] private SpriteFrameAnimator _animator;
        [Tooltip("돌아볼 때 좌우로 뒤집는 몸")]
        [SerializeField] private Transform _body;
        [SerializeField] private float _breath = 0.012f;
        [SerializeField] private float _breathSpeed = 3.2f;
        [Tooltip("딴짓을 하는 간격(초, 최소~최대)")]
        [SerializeField] private Vector2 _interval = new Vector2(1.6f, 3.4f);
        [SerializeField] private float _lookSeconds = 0.7f;
        [SerializeField] private float _hopHeight = 0.45f;
        [SerializeField] private float _hopSeconds = 0.35f;
        [Tooltip("신기록일 때 연달아 뛰는 횟수")]
        [SerializeField] private int _cheerHops = 5;
        [Header("누르기")]
        [Tooltip("이 시간(초) 안에 이만큼 이어서 누르면 어지러워서 한 바퀴 돈다")]
        [SerializeField] private float _pokeWindow = 0.9f;
        [SerializeField] private int _dizzyPokes = 5;
        [SerializeField] private float _dizzySeconds = 1.1f;
        [Tooltip("불안할 때 떨리는 폭(유닛), 펀치 기계와 앞을 번갈아 보는 간격(초)")]
        [SerializeField] private float _tremble = 0.045f;
        [SerializeField] private float _glanceSeconds = 0.4f;
        [Tooltip("발끝에서 몸 가운데까지의 높이(유닛). 한 바퀴 돌 때의 축")]
        [SerializeField] private float _bodyCenter = 0.8f;

        private Vector3 _home;
        private float _wait;
        private float _look;
        private float _hop = float.MaxValue;
        private int _next;
        private int _cheers;
        private int _pokes;
        private float _pokedAt;
        private float _dizzy;
        private bool _spinning;
        private bool _worried;
        private float _worriedFor;

        /// <summary>home에 서서 기다리기 시작한다.</summary>
        public void Begin(Vector3 home)
        {
            _home = home;
            _look = 0;
            _hop = float.MaxValue;
            Calm();
            Turn(1);
            enabled = true;
        }

        /// <summary>눌렸다. 폴짝 뛰거나 허둥대고, 계속 누르면 어지러워서 한 바퀴 돈다. 어지러워졌으면 true.</summary>
        public bool Poke()
        {
            if (_dizzy > 0)
            {
                _pop.Play();
                return false;
            }

            _pokes = Time.time - _pokedAt < _pokeWindow ? _pokes + 1 : 1;
            _pokedAt = Time.time;
            _wait = _interval.y;
            _pop.Play();
            if (_worried)
            {
                return false; // 불안해서 다른 데 정신이 없다
            }

            if (_pokes >= _dizzyPokes)
            {
                _pokes = 0;
                _dizzy = _dizzySeconds;
                _spinning = true;
                _look = 0;
                _hop = 0;
                _animator.Cut("stand_hurt");
                return true;
            }

            if (_pokes % 2 == 1)
            {
                _hop = 0;
                _animator.Shoot("cheer");
            }
            else
            {
                _look = _lookSeconds;
                _animator.Shoot("stand_flail");
            }

            return false;
        }

        /// <summary>펀치 기계가 움직인다. 식은땀을 흘리며 기계를 힐끔거린다.</summary>
        public void Worry()
        {
            _dizzy = 0;
            _look = 0;
            _worried = true;
            _worriedFor = 0;
            _animator.Cut("brace");
        }

        /// <summary>주먹이 코앞에서 멈췄다. 펄쩍 뛰며 허둥댄다.</summary>
        public void Startle()
        {
            _hop = 0;
            _pop.Play();
            _animator.Cut("stand_flail");
        }

        /// <summary>맞지 않았다. 한숨 돌린다.</summary>
        public void Relax()
        {
            Calm();
            _wait = _interval.y;
            _animator.Cut("idle");
            _animator.Shoot("yawn");
        }

        private void Calm()
        {
            _worried = false;
            _spinning = false;
            _dizzy = 0;
            transform.rotation = Quaternion.identity;
        }

        /// <summary>신기록을 세우고 돌아와 폴짝폴짝 뛴다.</summary>
        public void Cheer()
        {
            _cheers = _cheerHops;
            _hop = float.MaxValue;
        }

        public void End()
        {
            _cheers = 0;
            Calm();
            enabled = false;
            Turn(1);
            _pop.SetStretch(0);
        }

        private void Update()
        {
            _pop.SetStretch(_breath * Mathf.Sin(Time.time * _breathSpeed));
            _wait -= Time.deltaTime;
            if (_dizzy > 0)
            {
                _dizzy -= Time.deltaTime;
                if (_dizzy <= 0)
                {
                    _animator.Cut("idle");
                }
            }

            if (_wait <= 0 && !_worried && _dizzy <= 0)
            {
                _wait = Random.Range(_interval.x, _interval.y);
                Fidget(_next++ % 4);
            }

            if (_cheers > 0 && _hop > _hopSeconds)
            {
                _cheers--;
                _hop = 0;
                _animator.Shoot("cheer");
                _wait = _interval.y;
                _pop.Play();
            }

            _look -= Time.deltaTime;
            _worriedFor += Time.deltaTime;
            var glancing = _worried && (int)(_worriedFor / _glanceSeconds) % 3 != 1; // 거의 기계만 보다가 잠깐 앞을 본다
            Turn(_look > 0 || glancing ? -1 : 1);
            _hop += Time.deltaTime;
            var t = Mathf.Clamp01(_hop / _hopSeconds);
            var shiver = _worried ? Random.Range(-_tremble, _tremble) : 0;
            transform.position = _home + new Vector3(shiver, _hopHeight * 4 * t * (1 - t), 0);
            if (_spinning)
            {
                transform.rotation = Quaternion.Euler(0, 0, 360 * (1 - t));
                transform.position += Vector3.up * _bodyCenter - transform.up * _bodyCenter; // 발끝이 아니라 몸 가운데를 축으로 돈다
                _spinning = t < 1;
            }
        }

        private void Fidget(int kind)
        {
            switch (kind)
            {
                case 0:
                    _look = _lookSeconds;
                    break;
                case 1:
                    _animator.Shoot("tap");
                    break;
                case 2:
                    _hop = 0;
                    break;
                default:
                    _animator.Shoot("yawn");
                    break;
            }
        }

        private void Turn(int side)
        {
            var scale = _body.localScale;
            scale.x = Mathf.Abs(scale.x) * side;
            _body.localScale = scale;
        }
    }
}
