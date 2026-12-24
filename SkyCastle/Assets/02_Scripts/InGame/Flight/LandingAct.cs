using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 땅에 꽂힌 뒤의 짧은 연기: 버둥거리다가 뽕 빠져나와 한 바퀴 반 돌고, 어지러워하다가 아무 일 없었다는 듯 선다.
    /// 그동안 꼬마 펭귄들이 구경하러 온다. 결과 영수증과 함께 흐르고, 출발대로 돌아가면 어디서든 멈춘다.
    /// </summary>
    public sealed class LandingAct : MonoBehaviour
    {
        private enum Step
        {
            None,
            Stuck,
            Out,
            Dizzy,
        }

        [SerializeField] private Transform _penguin;
        [SerializeField] private SpriteFrameAnimator _animator;
        [SerializeField] private PopEffect _pop;
        [SerializeField] private PenguinIdle _idle;
        [SerializeField] private PenguinOutfit _outfit;
        [SerializeField] private StageEffects _effects;
        [Tooltip("구경꾼. 앞의 것은 오른쪽, 뒤의 것은 왼쪽에서 온다")]
        [SerializeField] private Onlooker[] _onlookers;
        [Tooltip("버둥거리는 시간(초), 기우뚱거리는 각도와 빠르기, 한 번 힘주는 시간(초)과 그때 들리는 높이(유닛)")]
        [SerializeField] private float _stuckSeconds = 1.15f;
        [SerializeField] private float _wriggle = 10f;
        [SerializeField] private float _wriggleSpeed = 30f;
        [SerializeField] private float _heaveSeconds = 0.38f;
        [SerializeField] private float _heave = 0.16f;
        [Tooltip("처박히는 순간: 내리꽂히는 높이(유닛)와 시간(초), 너무 깊이 들어갔다가 되튀는 깊이(유닛), 버둥거리기까지 뜸 들이는 시간(초)")]
        [SerializeField] private float _plungeHeight = 1.4f;
        [SerializeField] private float _plungeSeconds = 0.07f;
        [SerializeField] private float _plungeDepth = 0.35f;
        [SerializeField] private float _stunSeconds = 0.3f;
        [SerializeField] private LandHole _hole;
        [SerializeField] private RegionGround _ground;
        [Tooltip("빠져나와 떠 있는 시간(초)과 높이(유닛), 도는 각도")]
        [SerializeField] private float _outSeconds = 0.5f;
        [SerializeField] private float _outHeight = 2.4f;
        [SerializeField] private float _outSpin = 360f;
        [SerializeField] private float _dizzySeconds = 0.55f;
        [Tooltip("발끝에서 몸 가운데와 머리까지의 높이(유닛)")]
        [SerializeField] private float _bodyCenter = 0.8f;
        [SerializeField] private float _headHeight = 1.6f;
        [Tooltip("구경꾼이 나타나는 거리와 멈춰 서는 거리(펭귄에서 옆으로, 유닛)")]
        [SerializeField] private float _crowdFrom = 6.5f;
        [SerializeField] private float _crowdAt = 2.1f;
        [Tooltip("둘째 구경꾼이 늦게 오는 시간(초)과 더 멀리 서는 거리(유닛)")]
        [SerializeField] private float _crowdLag = 0.2f;
        [SerializeField] private float _crowdGap = 0.15f;
        [SerializeField] private int _cheerHops = 5;

        private Step _step;
        private float _time;
        private Vector3 _from;
        private float _angle;
        private Vector3 _stand;
        private bool _record;

        /// <summary>지금 꽂힌 자세에서 시작한다. stand는 빠져나와 서는 자리(구멍 앞), groundY는 구경꾼이 걷는 높이. crowd만큼 구경꾼이 온다.</summary>
        public void Play(Vector3 stand, float groundY, bool record, int crowd)
        {
            _step = Step.Stuck;
            _time = 0;
            _from = _penguin.position;
            _angle = _penguin.eulerAngles.z;
            _stand = stand;
            _record = record;
            for (var i = 0; i < _onlookers.Length && i < crowd; i++)
            {
                var side = i % 2 == 0 ? 1 : -1;
                var spot = new Vector3(stand.x + side * (_crowdAt + i * _crowdGap), groundY, 0);
                _onlookers[i].Come(new Vector3(stand.x + side * _crowdFrom, groundY, 0), spot, stand.x, i * _crowdLag);
            }
        }

        /// <summary>연기를 멈추고 구경꾼을 돌려보낸다.</summary>
        public void Clear()
        {
            _step = Step.None;
            foreach (var onlooker in _onlookers)
            {
                onlooker.Hide();
            }
        }

        private void Update()
        {
            if (_step == Step.None)
            {
                return;
            }

            _time += Time.deltaTime;
            switch (_step)
            {
                case Step.Stuck:
                    Wriggle();
                    break;
                case Step.Out:
                    Fall();
                    break;
                default:
                    if (_time >= _dizzySeconds)
                    {
                        Recover();
                    }

                    break;
            }
        }

        /// <summary>처박힌 순간의 높이. 쑥 내리꽂혀 너무 깊이 들어갔다가 튕겨 올라와 잦아든다.</summary>
        private float Plunge()
        {
            const float Fade = 11;
            const float Bounce = 30;
            var after = _time - _plungeSeconds;
            return after < 0 ? Mathf.Lerp(_plungeHeight, -_plungeDepth, _time / _plungeSeconds)
                : -_plungeDepth * Mathf.Exp(-after * Fade) * Mathf.Cos(after * Bounce);
        }

        /// <summary>박힌 머리를 축으로 기우뚱거리며 끙끙 힘을 준다.</summary>
        private void Wriggle()
        {
            var struggling = Mathf.Max(0, _time - _stunSeconds);
            var effort = Mathf.Abs(Mathf.Sin(struggling / _heaveSeconds * Mathf.PI));
            var head = _from + Quaternion.Euler(0, 0, _angle) * Vector3.up * _headHeight;
            var rotation = Quaternion.Euler(0, 0, _angle + _wriggle * effort * Mathf.Sin(_time * _wriggleSpeed));
            _penguin.SetPositionAndRotation(head - rotation * Vector3.up * _headHeight + Vector3.up * (_heave * effort + Plunge()), rotation);
            if (_time < _stuckSeconds)
            {
                return;
            }

            Begin(Step.Out);
            _from = _penguin.position + _penguin.up * _bodyCenter;
            _angle = _penguin.eulerAngles.z;
            _animator.Cut("roll");
            _pop.Play();
            _effects.Unstick(_penguin.position);
            foreach (var onlooker in _onlookers)
            {
                onlooker.Hop(1); // 깜짝이야
            }
        }

        /// <summary>몸 가운데를 축으로 돌며 날아올라 stand에 내려선다.</summary>
        private void Fall()
        {
            var t = Mathf.Clamp01(_time / _outSeconds);
            var rotation = Quaternion.Euler(0, 0, Mathf.Lerp(_angle, -_outSpin, t));
            var center = Vector3.Lerp(_from, _stand + Vector3.up * _bodyCenter, t) + Vector3.up * (_outHeight * 4 * t * (1 - t));
            _penguin.SetPositionAndRotation(center - rotation * Vector3.up * _bodyCenter, rotation);
            if (t > 0.35f)
            {
                _hole.Release(); // 구멍이나 기물 위로 다 올라왔다
                _ground.Release();
            }

            if (t < 1)
            {
                return;
            }

            Begin(Step.Dizzy);
            _penguin.SetPositionAndRotation(_stand, Quaternion.identity);
            _outfit.Tuck(false);
            _pop.Play();
            _animator.Cut("stand_hurt");
        }

        /// <summary>정신을 차렸다. 신기록이면 다 같이 뛰고, 아니면 하품을 한다.</summary>
        private void Recover()
        {
            _step = Step.None;
            _animator.Cut("idle");
            _idle.Begin(_stand);
            if (!_record)
            {
                _animator.Shoot("yawn");
                return;
            }

            _idle.Cheer();
            foreach (var onlooker in _onlookers)
            {
                onlooker.Hop(_cheerHops);
            }
        }

        private void Begin(Step step)
        {
            _step = step;
            _time = 0;
        }
    }
}
