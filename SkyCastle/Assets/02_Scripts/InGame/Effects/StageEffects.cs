using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 무대의 연출을 한곳에 모은다: 카메라, 속도선, 잔상, 튀는 조각들, 소리.
    /// 보여 주기만 하고 거리나 돈에는 영향을 주지 않는다.
    /// </summary>
    public sealed class StageEffects : MonoBehaviour
    {
        [SerializeField] private CameraEffects _camera;
        [SerializeField] private CameraWork _work;
        [SerializeField] private SpeedLines _lines;
        [SerializeField] private AfterImage _afterImage;
        [SerializeField] private SpeedAura _aura;
        [SerializeField] private StageAudio _audio;
        [Header("튀는 조각")]
        [SerializeField] private ParticleSystem _stars;
        [SerializeField] private ParticleSystem _dust;
        [SerializeField] private ParticleSystem _feathers;
        [SerializeField] private ParticleSystem _drops;
        [SerializeField] private ParticleSystem _confetti;
        [SerializeField] private ParticleSystem _coins;
        [Tooltip("동전이 쏟아지는 복주머니")]
        [SerializeField] private LuckyPouch _pouch;
        [Tooltip("복주머니 레벨이 낮을 때와 높을 때 펭귄이 흘리는 동전 수(초당)와 그 레벨")]
        [SerializeField] private Vector2 _coinRate = new Vector2(3f, 30f);
        [SerializeField] private int _coinMaxLevel = 40;
        [Header("세기")]
        [Tooltip("화면에서 이 속력(유닛/초)부터 빠르다고 보고, 뒤 값에서 가장 빠르다고 본다")]
        [SerializeField] private Vector2 _fast = new Vector2(7f, 22f);
        [Header("속도 단계")]
        [Tooltip("느린 것부터. 비행의 화면 속력이 From을 넘으면 그 단계까지 차례로 오른다")]
        [SerializeField] private SpeedTier[] _tiers;
        [Tooltip("발사하고 한 단계씩 오르는 간격(초), 단계가 오를 때 카메라가 확 멀어지는 배율, 펭귄이 떨리는 폭(유닛)")]
        [SerializeField] private float _tierInterval = 0.22f;
        [SerializeField] private float _tierKick = 1.2f;
        [Tooltip("순풍이 불 때 카메라가 멀어지는 배율")]
        [SerializeField] private float _gustKick = 1.07f;
        [Tooltip("하늘에서 좋은 것과 나쁜 것에 부딪힐 때 카메라가 다가오는 배율")]
        [SerializeField] private Vector2 _bumpKick = new Vector2(0.93f, 0.84f);
        [Tooltip("높이 구간을 넘을 때의 흔들림(0~1)")]
        [SerializeField] private float _zoneShake = 0.45f;
        [SerializeField] private float _tremble = 0.07f;
        [Tooltip("펭귄 발끝에서 몸 가운데까지의 높이(유닛)")]
        [SerializeField] private float _bodyCenter = 0.45f;
        [Tooltip("착지 흔들림의 세기(느릴 때~빠를 때)")]
        [SerializeField] private Vector2 _landShake = new Vector2(0.45f, 1f);
        [Tooltip("미끄러질 때 물방울을 튀기는 간격(초, 느릴 때~빠를 때)")]
        [SerializeField] private Vector2 _sprayInterval = new Vector2(0.09f, 0.025f);
        [Tooltip("이만큼 몰아서 날갯짓하면 땀이 난다. 연타 열기는 1초에 뒤 값만큼 식는다")]
        [SerializeField] private float _sweatHeat = 4f;
        [SerializeField] private float _cooling = 3f;

        private float _nextSpray;
        private float _heat;
        private float _nextTier;
        private float _coinTrail;
        private float _coinDue;

        /// <summary>한 단계 빨라졌다. 단계 번호(1부터)와 이름.</summary>
        public event Action<int, string> TierReached;

        /// <summary>지금 속도 단계. 0이면 아직 느리다.</summary>
        public int Tier { get; private set; }

        /// <summary>빠를수록 펭귄이 떨리는 만큼의 어긋남.</summary>
        public Vector2 Tremble => Tier == 0 ? Vector2.zero : UnityEngine.Random.insideUnitCircle * (_tremble * Speed);

        /// <summary>지금 화면에서 얼마나 빠른가(0~1).</summary>
        public float Speed { get; private set; }

        private void Update() => _heat = Mathf.Max(0, _heat - _cooling * Time.deltaTime);

        /// <summary>모두 멈추고 지운다.</summary>
        public void Clear()
        {
            Speed = _heat = _pouch.Wind = 0;
            Tier = 0;
            _aura.Clear();
            _audio.Rest();
            _work.Clear();
            _lines.Clear();
            _afterImage.Clear();
            foreach (var system in new[] { _stars, _dust, _feathers, _drops, _confetti, _coins })
            {
                system.Clear();
            }
        }

        /// <summary>무대가 왼쪽으로 밀려난 거리(유닛).</summary>
        public void SetScroll(float scrolled) => _camera.SetScroll(scrolled);

        /// <summary>펭귄의 몸집(0~1). 클수록 덜 다가간다.</summary>
        public void SetBulk(float bulk) => _work.SetBulk(bulk);

        /// <summary>로그인 화면에서 듣던 배경음악을 그 자리(초)부터 잇는다.</summary>
        public void ContinueMusic(float time) => _audio.ContinueMusic(time);

        /// <summary>발사 버튼을 눌렀다. 펀치를 기다리며 움찔하고, 음악이 멈춘다.</summary>
        public void Brace(Vector3 at)
        {
            _work.Brace(Center(at));
            _audio.Hush();
        }

        /// <summary>출발대에서 펀치에 맞는 순간의 구도와 비행 음악. 펀치 소리와 조각은 Punch가 낸다.</summary>
        public void Hit(Vector3 at)
        {
            _work.Hit(Center(at));
            _audio.StartFlight();
        }

        /// <summary>비행을 마치고 출발대로 돌아왔다.</summary>
        public void Arrive() => _work.Arrive();

        /// <summary>루프나 끊어진 다리에 들어섰다.</summary>
        public void EnterSpan() => _work.Span();

        /// <summary>대포가 펭귄을 쏘아 올렸다.</summary>
        public void Cannon(Vector3 at)
        {
            _work.Cannon();
            Punch(at + Vector3.up * _bodyCenter, 1);
        }

        /// <summary>긴 내리막을 다 내려왔다. power 0~1.</summary>
        public void Swoop(Vector3 at, float power)
        {
            _camera.Shake(Mathf.Lerp(0.3f, 0.8f, power));
            _audio.Whoosh(power);
            Burst(_drops, at, 6 + (int)(power * 14));
            Burst(_stars, at, (int)(power * 8));
        }

        /// <summary>가만히 서 있는 펭귄에게 바짝 다가간다.</summary>
        public void Portrait(Vector3 at) => _work.Portrait(Center(at));

        /// <summary>펭귄에게서 천천히 물러나 무대 전체를 본다.</summary>
        public void StepBack() => _work.StepBack();

        /// <summary>점프대를 만드는 동안 box가 다 보이게 한다. 점프대를 볼 수 있는 자리를 돌려준다.</summary>
        public Rect Survey(Rect box) => _work.Survey(box);

        /// <summary>펀치나 대포의 충격. power 0~1.</summary>
        public void Punch(Vector3 at, float power)
        {
            _camera.Shake(Mathf.Lerp(0.5f, 1, power));
            _audio.Punch(power);
            Burst(_stars, at, 5 + (int)(power * 9));
            Burst(_dust, at, 4);
        }

        /// <summary>슬라이드를 타는 중. 발밑에서 물방울이 튄다. speed는 화면에서의 속력(유닛/초), progress는 길의 어디쯤인지(0~1). 점프대에서는 thrill(0~1)이 구도를 정하고, 슬라이드에서는 -1이다.</summary>
        public void Slide(Vector3 at, Vector2 direction, float speed, bool grounded, float progress, float thrill)
        {
            SetSpeed(speed, direction, at.y);
            if (thrill < 0)
            {
                _work.Slide(Center(at), progress);
            }
            else
            {
                _work.Ride(Center(at), thrill);
            }

            _nextSpray -= Time.deltaTime;
            if (grounded && _nextSpray <= 0)
            {
                _nextSpray = Mathf.Lerp(_sprayInterval.x, _sprayInterval.y, Speed);
                Burst(_drops, at, 1);
            }
        }

        /// <summary>날아가는 중. cruise는 이 비행의 화면 속력이고 속도 단계를 정한다. left는 땅에 닿기까지 남은 시간(초).</summary>
        public void Fly(Vector3 at, Vector2 direction, float speed, float cruise, bool climbing, float left)
        {
            SetSpeed(speed, direction, at.y);
            _nextTier -= Time.deltaTime;
            if (_nextTier <= 0 && Tier < _tiers.Length && cruise >= _tiers[Tier].From)
            {
                RaiseTier(at, direction);
            }

            DropCoins();
            _aura.Show(at + Vector3.up * _bodyCenter, direction, Speed);
            _work.Fly(Center(at), Speed, climbing, left);
        }

        private void RaiseTier(Vector3 at, Vector2 direction)
        {
            var tier = _tiers[Tier++];
            _nextTier = _tierInterval;
            _aura.Show(at + Vector3.up * _bodyCenter, direction, Speed);
            _aura.Enter(tier, direction);
            _lines.Tint(tier.LineColor);
            _afterImage.Tint(tier.GhostColor);
            _camera.Shake(tier.Shake);
            _camera.Kick(_tierKick);
            TierReached?.Invoke(Tier, tier.Name);
        }

        /// <summary>다음 높이 구간으로 올라섰다.</summary>
        public void CrossZone()
        {
            _camera.Shake(_zoneShake);
            _work.Zone();
        }

        /// <summary>복주머니 레벨만큼 나는 동안 동전을 흘린다.</summary>
        public void SetCoinTrail(int level)
        {
            _coinDue = 0;
            _coinTrail = level > 0 ? Mathf.Lerp(_coinRate.x, _coinRate.y, (float)level / _coinMaxLevel) : 0;
        }

        private void DropCoins()
        {
            _coinDue += _coinTrail * Time.deltaTime;
            for (; _coinDue >= 1; _coinDue--)
            {
                Burst(_coins, _pouch.Mouth, 1);
            }
        }

        /// <summary>제트 팩이 불을 뿜어 다시 솟구친다.</summary>
        public void Jet(Vector3 at)
        {
            _camera.Shake(0.7f);
            _work.Jet();
            Burst(_dust, at, 12);
            Burst(_stars, at, 5);
        }

        /// <summary>순풍이 확 분다.</summary>
        public void Gust()
        {
            _camera.Kick(_gustKick);
            _audio.Whoosh(0.3f);
        }

        /// <summary>구름에 튕겨 오른다.</summary>
        public void Bounce(Vector3 at)
        {
            _camera.Shake(0.5f);
            Burst(_dust, at, 14);
            Burst(_stars, at, 6);
        }

        public void Launch(Vector3 at, float vigor)
        {
            _camera.Shake(0.35f * vigor);
            _audio.Launch(Speed * vigor);
            Burst(_drops, at, (int)(12 * vigor));
        }

        /// <summary>날갯짓. 몰아서 누르면 땀이 난다.</summary>
        public void Flap(Vector3 at)
        {
            _heat++;
            Burst(_feathers, at, 1);
            if (_heat > _sweatHeat)
            {
                Burst(_drops, at, 1);
            }
        }

        /// <summary>하늘에서 무언가에 부딪혔다.</summary>
        public void Bump(Vector3 at, SkyKind kind)
        {
            _camera.Shake(kind == SkyKind.Bad ? 0.8f : 0.45f);
            _camera.Kick(kind == SkyKind.Bad ? _bumpKick.y : _bumpKick.x);
            Burst(kind == SkyKind.Bad ? _dust : _stars, at, 7);
        }

        /// <summary>땅에 꽂혔다. 떨어지던 속력이 셀수록 크게 흔들린다.</summary>
        public void Land(Vector3 at)
        {
            _camera.Shake(Mathf.Lerp(_landShake.x, _landShake.y, Speed));
            _work.Land(Center(at));
            _audio.StopFlight();
            _audio.Land(Speed);
            Burst(_dust, at, 6 + (int)(Speed * 8));
            Burst(_stars, at, 4);
            _lines.Show(0, Vector2.zero, at.y);
            _afterImage.Show(0);
            _aura.Fade();
            _pouch.Wind = 0;
        }

        /// <summary>땅에 꽂힌 펭귄이 뽕 빠져나왔다.</summary>
        public void Unstick(Vector3 at)
        {
            _camera.Shake(0.3f);
            _audio.Quack(1.25f);
            Burst(_dust, at, 7);
        }

        /// <summary>신기록. 위에서 색종이가 떨어진다.</summary>
        public void Celebrate()
        {
            _work.Record();
            _confetti.Emit(60);
        }

        private Vector2 Center(Vector3 at) => at + Vector3.up * _bodyCenter;

        private void SetSpeed(float speed, Vector2 direction, float centerY)
        {
            var target = Mathf.InverseLerp(_fast.x, _fast.y, speed);
            Speed = Mathf.MoveTowards(Speed, target, 3 * Time.deltaTime);
            _pouch.Wind = Speed;
            _lines.Show(Speed, direction, centerY);
            _audio.SetSpeed(Speed);
            _afterImage.Show(Speed);
        }

        // ---- 대기 중 장난(StagePokes) ----

        /// <summary>펭귄이 눌렸다. 깃털이 날리고, 어지러우면 별이 돈다.</summary>
        public void PokePenguin(Vector3 at, bool dizzy)
        {
            Burst(dizzy ? _stars : _feathers, at, dizzy ? 8 : 3);
            _audio.Quack(dizzy ? 0.7f : 1);
        }

        /// <summary>해가 눌렸다. 처음엔 놀라고 더 누르면 간지러워한다.</summary>
        public void PokeSun(Vector3 at, bool tickled)
        {
            Burst(_stars, at, tickled ? 6 : 3);
            if (tickled)
            {
                _audio.Giggle();
            }
            else
            {
                _audio.Yelp(0.7f);
            }
        }

        public void ChargePunch() => _audio.Charge();

        /// <summary>주먹이 펭귄 코앞에서 멈췄다.</summary>
        public void FeintPunch(Vector3 at)
        {
            _camera.Shake(0.45f);
            _audio.Quack(1.5f);
            Burst(_dust, at, 4);
        }

        /// <summary>펀치 기계의 힘이 빠졌다.</summary>
        public void FizzlePunch(Vector3 at)
        {
            _audio.Fizzle();
            Burst(_dust, at, 10);
        }

        /// <summary>식은땀 한 방울.</summary>
        public void Sweat(Vector3 at) => Burst(_drops, at, 1);

        private static void Burst(ParticleSystem system, Vector3 at, int count)
        {
            system.transform.position = at;
            system.Emit(count);
        }
    }
}
