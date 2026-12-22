using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 무대의 움직임 연출을 한곳에 모은다: 카메라, 속도선, 잔상, 튀는 조각들.
    /// 보여 주기만 하고 거리나 돈에는 영향을 주지 않는다.
    /// </summary>
    public sealed class StageEffects : MonoBehaviour
    {
        [SerializeField] private CameraEffects _camera;
        [SerializeField] private SpeedLines _lines;
        [SerializeField] private AfterImage _afterImage;
        [Header("튀는 조각")]
        [SerializeField] private ParticleSystem _stars;
        [SerializeField] private ParticleSystem _dust;
        [SerializeField] private ParticleSystem _feathers;
        [SerializeField] private ParticleSystem _drops;
        [SerializeField] private ParticleSystem _confetti;
        [Header("세기")]
        [Tooltip("화면에서 이 속력(유닛/초)부터 빠르다고 보고, 뒤 값에서 가장 빠르다고 본다")]
        [SerializeField] private Vector2 _fast = new Vector2(7f, 22f);
        [Tooltip("가장 빠를 때 카메라가 멀어지는 배율, 착지했을 때 다가가는 배율")]
        [SerializeField] private float _farZoom = 1.14f;
        [SerializeField] private float _landZoom = 0.92f;
        [Tooltip("착지 흔들림의 세기(느릴 때~빠를 때)")]
        [SerializeField] private Vector2 _landShake = new Vector2(0.45f, 1f);
        [Tooltip("미끄러질 때 물방울을 튀기는 간격(초, 느릴 때~빠를 때)")]
        [SerializeField] private Vector2 _sprayInterval = new Vector2(0.09f, 0.025f);
        [Tooltip("이만큼 몰아서 날갯짓하면 땀이 난다. 연타 열기는 1초에 뒤 값만큼 식는다")]
        [SerializeField] private float _sweatHeat = 4f;
        [SerializeField] private float _cooling = 3f;

        private float _nextSpray;
        private float _heat;

        /// <summary>지금 화면에서 얼마나 빠른가(0~1).</summary>
        public float Speed { get; private set; }

        private void Update() => _heat = Mathf.Max(0, _heat - _cooling * Time.deltaTime);

        /// <summary>모두 멈추고 지운다.</summary>
        public void Clear()
        {
            Speed = _heat = 0;
            _camera.ResetView();
            _lines.Clear();
            _afterImage.Clear();
            foreach (var system in new[] { _stars, _dust, _feathers, _drops, _confetti })
            {
                system.Clear();
            }
        }

        /// <summary>펀치에 맞았다. power 0~1.</summary>
        public void Punch(Vector3 at, float power)
        {
            _camera.Shake(Mathf.Lerp(0.5f, 1, power));
            Burst(_stars, at, 5 + (int)(power * 9));
            Burst(_dust, at, 4);
        }

        /// <summary>슬라이드를 타는 중. 발밑에서 물방울이 튄다. speed는 화면에서의 속력(유닛/초).</summary>
        public void Slide(Vector3 at, Vector2 direction, float speed, bool grounded)
        {
            SetSpeed(speed, direction, at.y);
            _nextSpray -= Time.deltaTime;
            if (grounded && _nextSpray <= 0)
            {
                _nextSpray = Mathf.Lerp(_sprayInterval.x, _sprayInterval.y, Speed);
                Burst(_drops, at, 1);
            }
        }

        /// <summary>날아가는 중. 빠를수록 카메라가 멀어진다.</summary>
        public void Fly(Vector3 at, Vector2 direction, float speed)
        {
            SetSpeed(speed, direction, at.y);
            _camera.Zoom(Mathf.Lerp(1, _farZoom, Speed));
        }

        public void Launch(Vector3 at)
        {
            _camera.Shake(0.35f);
            Burst(_drops, at, 12);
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
            Burst(kind == SkyKind.Bad ? _dust : _stars, at, 7);
        }

        /// <summary>땅에 꽂혔다. 떨어지던 속력이 셀수록 크게 흔들린다.</summary>
        public void Land(Vector3 at)
        {
            _camera.Shake(Mathf.Lerp(_landShake.x, _landShake.y, Speed));
            _camera.Zoom(_landZoom);
            Burst(_dust, at, 6 + (int)(Speed * 8));
            Burst(_stars, at, 4);
            _lines.Show(0, Vector2.zero, at.y);
            _afterImage.Show(0);
        }

        /// <summary>신기록. 위에서 색종이가 떨어진다.</summary>
        public void Celebrate() => _confetti.Emit(60);

        private void SetSpeed(float speed, Vector2 direction, float centerY)
        {
            var target = Mathf.InverseLerp(_fast.x, _fast.y, speed);
            Speed = Mathf.MoveTowards(Speed, target, 3 * Time.deltaTime);
            _lines.Show(Speed, direction, centerY);
            _afterImage.Show(Speed);
        }

        private static void Burst(ParticleSystem system, Vector3 at, int count)
        {
            system.transform.position = at;
            system.Emit(count);
        }
    }
}
