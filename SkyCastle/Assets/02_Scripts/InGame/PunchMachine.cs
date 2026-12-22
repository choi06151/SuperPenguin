using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>슬라이드 출발대 맨 왼쪽의 펀치 기계. 주먹이 뒤로 빠졌다가 앞으로 내질러 펭귄을 밀쳐 낸다.</summary>
    public sealed class PunchMachine : MonoBehaviour
    {
        private enum Phase
        {
            Rest,
            WindUp,
            Strike,
            Hold,
            Retract,
        }

        [SerializeField] private Transform _fist;
        [Tooltip("슬라이드 출발점에서 기계 몸통까지의 거리. 출발대 높이가 바뀌어도 이 간격을 지킨다")]
        [SerializeField] private Vector2 _deckOffset = new Vector2(0.7f, 0.9f);
        [Tooltip("주먹이 완전히 들어가 있을 때 주먹 그림의 가로 위치(몸통 기준)")]
        [SerializeField] private float _restX = -0.2f;
        [Tooltip("내지를 때 앞으로 나가는 거리")]
        [SerializeField] private float _reach = 0.6f;
        [Tooltip("내지르기 전에 뒤로 빼는 거리")]
        [SerializeField] private float _windBack = 0.25f;
        [SerializeField] private float _windUpSeconds = 0.18f;
        [Tooltip("약한 펀치와 센 펀치의 내지르는 시간(초)")]
        [SerializeField] private float _slowStrike = 0.14f;
        [SerializeField] private float _fastStrike = 0.05f;
        [Tooltip("이 속력 이하는 약한 펀치, 이 속력 이상은 가장 센 펀치로 본다(속력이 몇 자리씩 커지므로 로그로 비교한다)")]
        [SerializeField] private float _weakPush = 7f;
        [SerializeField] private float _strongPush = 2000f;
        [SerializeField] private float _holdSeconds = 0.25f;
        [SerializeField] private float _retractSeconds = 0.5f;

        [Header("외관")]
        [SerializeField] private SpriteRenderer _bodyRenderer;
        [SerializeField] private SpriteRenderer _fistRenderer;
        [SerializeField] private Transform _needle;
        [SerializeField] private PopEffect _pop;
        [SerializeField] private PunchStage[] _stages;
        [Tooltip("펀치 강화 몇 레벨마다 다음 단계 그림으로 바뀌는가")]
        [SerializeField] private int _levelsPerStage = 5;
        [Tooltip("이 레벨에서 바늘이 끝까지 돌고 주먹이 가장 커진다")]
        [SerializeField] private int _maxLevel = 40;
        [Tooltip("계기판 바늘이 가운데에서 좌우로 도는 최대 각도")]
        [SerializeField] private float _needleAngle = 120f;
        [SerializeField] private float _maxFistScale = 1.25f;
        [Tooltip("주먹 그림 가운데에서 앞 끝까지의 거리. 주먹이 커져도 앞 끝 자리를 지킨다")]
        [SerializeField] private float _fistFront = 0.9f;

        private int _level = -1;
        private float _fistShift;
        private Phase _phase;
        private float _time;
        private float _strikeSeconds;

        /// <summary>주먹이 펭귄에 닿았다(내지르기가 끝났다).</summary>
        public bool Hit { get; private set; }

        /// <summary>출발대가 있는 점에 맞춰 기계를 놓는다.</summary>
        public void Place(Vector3 deckStart) => transform.position = deckStart + (Vector3)_deckOffset;

        /// <summary>펀치 강화 레벨에 맞는 외관. 바늘과 주먹 크기는 레벨마다, 그림은 단계마다 바뀐다.</summary>
        public void Show(int level)
        {
            if (level == _level)
            {
                return;
            }

            var stage = _stages[Mathf.Clamp(level / _levelsPerStage, 0, _stages.Length - 1)];
            _bodyRenderer.sprite = stage.Body;
            _fistRenderer.sprite = stage.Fist;
            var progress = Mathf.Clamp01((float)level / _maxLevel);
            _needle.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(_needleAngle, -_needleAngle, progress));
            var scale = Mathf.Lerp(1, _maxFistScale, progress);
            _fist.localScale = new Vector3(scale, scale, 1);
            _fistShift = (1 - scale) * _fistFront;
            if (_level >= 0 && level > _level)
            {
                _pop.Play();
            }

            _level = level;
        }

        public void Rest()
        {
            _phase = Phase.Rest;
            Hit = false;
            SetFist(0);
        }

        /// <summary>펀치가 얼마나 센가(0~1).</summary>
        public float Power(float push) =>
            Mathf.InverseLerp(Mathf.Log(_weakPush), Mathf.Log(_strongPush), Mathf.Log(Mathf.Max(0.01f, push)));

        /// <summary>펀치를 날린다. push가 클수록 더 빠르게 내지른다.</summary>
        public void Strike(float push)
        {
            Hit = false;
            _strikeSeconds = Mathf.Lerp(_slowStrike, _fastStrike, Power(push));
            _phase = Phase.WindUp;
            _time = 0;
        }

        private void Update()
        {
            if (_phase == Phase.Rest)
            {
                return;
            }

            _time += Time.deltaTime;
            switch (_phase)
            {
                case Phase.WindUp:
                    SetFist(-_windBack * Mathf.SmoothStep(0, 1, _time / _windUpSeconds));
                    Advance(_windUpSeconds, Phase.Strike);
                    break;
                case Phase.Strike:
                    SetFist(Mathf.Lerp(-_windBack, _reach, _time / _strikeSeconds));
                    if (_time >= _strikeSeconds)
                    {
                        Hit = true;
                        Advance(_strikeSeconds, Phase.Hold);
                    }

                    break;
                case Phase.Hold:
                    SetFist(_reach);
                    Advance(_holdSeconds, Phase.Retract);
                    break;
                case Phase.Retract:
                    SetFist(Mathf.Lerp(_reach, 0, Mathf.SmoothStep(0, 1, _time / _retractSeconds)));
                    Advance(_retractSeconds, Phase.Rest);
                    break;
            }
        }

        private void Advance(float seconds, Phase next)
        {
            if (_time >= seconds)
            {
                _phase = next;
                _time = 0;
            }
        }

        private void SetFist(float offset) =>
            _fist.localPosition = new Vector3(_restX + _fistShift + offset, _fist.localPosition.y, _fist.localPosition.z);
    }
}
