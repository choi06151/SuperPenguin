using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 장면마다 카메라 거리와 구도를 고른다. 바탕 구도(미끄러지기·날기·착지 후)가 늘 있고,
    /// 펀치·꼭대기·구간 돌파 같은 순간에는 잠깐 다른 구도로 바뀌었다가 돌아온다.
    /// </summary>
    public sealed class CameraWork : MonoBehaviour
    {
        [SerializeField] private CameraEffects _camera;
        [Tooltip("펭귄이 가장 뚱뚱할 때 다가가는 정도를 이만큼 덜어 낸다(0~1). 몸이 화면에 다 들어오게 한다")]
        [Range(0, 1)] [SerializeField] private float _bulkRoom = 0.55f;
        [Header("발사대")]
        [Tooltip("펀치를 기다리며 다가간다 / 맞는 순간")]
        [SerializeField] private CameraShot _brace = new CameraShot(0.62f, 0.85f, 0.16f);
        [SerializeField] private CameraShot _hit = new CameraShot(0.5f, 1f, 0.03f, 0.12f);
        [Tooltip("미끄러지기 시작할 때와 점프대 끝에 다다랐을 때")]
        [SerializeField] private CameraShot _slideStart = new CameraShot(0.72f, 0.75f, 0.2f);
        [SerializeField] private CameraShot _slideEnd = new CameraShot(1.15f, 0.2f, 0.25f);
        [Tooltip("점프대를 기어오를 때와 뚝 떨어질 때. 떨어질 때는 물러나 아찔한 높이를 보여 준다")]
        [SerializeField] private CameraShot _climb = new CameraShot(0.95f, 0.5f, 0.35f);
        [SerializeField] private CameraShot _plunge = new CameraShot(1.4f, 0.35f, 0.22f);
        [Tooltip("점프대를 만들 때 전체가 들어오게 물러나는 부드러움(초)과, 점프대가 차지해도 되는 화면의 위 끝(0~1)·양옆 여백(유닛)")]
        [SerializeField] private float _surveySeconds = 0.25f;
        [SerializeField] private float _surveyTop = 0.74f;
        [SerializeField] private float _surveyMargin = 1.2f;
        [Tooltip("점프대가 화면보다 높을 때 보고 있는 조각을 화면의 이 높이(0~1)보다 아래로 내리지 않는다. 그 아래는 상점이 가린다")]
        [SerializeField] private float _surveyLow = 0.5f;
        [Tooltip("루프와 끊어진 다리는 전체가 보이게, 대포는 가까이서")]
        [SerializeField] private CameraShot _loop = new CameraShot(1.35f, 0.3f, 0.18f, 0.6f);
        [SerializeField] private CameraShot _cannon = new CameraShot(0.6f, 0.9f, 0.1f, 0.35f);
        [Tooltip("다른 펭귄에게 놀러 가서 가까이 볼 때와 물러날 때")]
        [SerializeField] private CameraShot _portrait = new CameraShot(0.42f, 1f, 0.2f);
        [SerializeField] private CameraShot _whole = new CameraShot(1f, 0f, 0.35f);
        [Header("비행")]
        [Tooltip("느릴 때와 가장 빠를 때")]
        [SerializeField] private CameraShot _slow = new CameraShot(1f, 0.25f, 0.4f);
        [SerializeField] private CameraShot _fast = new CameraShot(1.45f, 0.1f, 0.3f);
        [Tooltip("길게 날 때 가까워졌다 멀어지는 정도와 한 번 오가는 시간(초)")]
        [SerializeField] private float _sway = 0.08f;
        [SerializeField] private float _swaySeconds = 5f;
        [Tooltip("꼭대기에서 멈칫할 때와 제트 팩이 터질 때 다가간다")]
        [SerializeField] private CameraShot _apex = new CameraShot(0.68f, 0.9f, 0.13f, 0.5f);
        [Tooltip("적어도 이 시간(초)은 올라간 뒤에, 땅까지 이 시간(초)보다 많이 남았을 때만 꼭대기 장면을 넣는다")]
        [SerializeField] private float _apexClimb = 0.5f;
        [SerializeField] private float _apexLeft = 1.8f;
        [Tooltip("새 높이 구간으로 올라서면 배경이 다 보이게 물러난다")]
        [SerializeField] private CameraShot _zone = new CameraShot(1.55f, 0f, 0.16f, 0.7f);
        [Header("착지")]
        [Tooltip("내려오며 떨어질 곳을 보여 주는 구도와 시작하는 때(땅까지 남은 초)")]
        [SerializeField] private CameraShot _aim = new CameraShot(1.35f, 0.15f, 0.35f);
        [SerializeField] private float _aimLeft = 2.2f;
        [Tooltip("땅에 닿기 직전까지 다가가는 구도와 시작하는 때(땅까지 남은 초)")]
        [SerializeField] private CameraShot _dive = new CameraShot(0.72f, 0.85f, 0.14f, 0, 0.2f);
        [SerializeField] private float _diveLeft = 0.7f;
        [Tooltip("꽂히는 순간 / 꽂힌 뒤 / 신기록일 때")]
        [SerializeField] private CameraShot _land = new CameraShot(0.46f, 1f, 0.05f, 0.5f, 0.3f);
        [SerializeField] private CameraShot _stuck = new CameraShot(0.5f, 1f, 0.5f, 0, 0.32f);
        [SerializeField] private CameraShot _record = new CameraShot(0.52f, 1f, 0.4f, 0, 0.32f);
        [Tooltip("출발대로 돌아올 때 이만큼 멀리서 다가온다")]
        [SerializeField] private float _arrive = 1.2f;

        private CameraShot _base;
        private CameraShot _moment;
        private Vector2 _subject;
        private float _hold;
        private float _climbed;
        private float _flown;
        private bool _playing;
        private float _bulk;

        /// <summary>바로 제자리로.</summary>
        public void Clear()
        {
            _playing = false;
            _hold = _climbed = _flown = 0;
            _camera.ResetView();
        }

        /// <summary>펭귄의 몸집과 장비가 얼마나 커졌는가(0~1).</summary>
        public void SetBulk(float bulk) => _bulk = Mathf.Clamp01(bulk);

        /// <summary>비행을 마치고 출발대로 돌아왔다.</summary>
        public void Arrive() => _camera.Kick(_arrive);

        /// <summary>서 있는 펭귄을 가까이서 본다.</summary>
        public void Portrait(Vector2 penguin) => SetBase(_portrait, penguin);

        /// <summary>무대 전체가 보이는 제자리로 천천히 물러난다.</summary>
        public void StepBack() => SetBase(_whole, _subject);

        public void Brace(Vector2 penguin) => SetBase(_brace, penguin);

        public void Hit(Vector2 penguin)
        {
            SetBase(_slideStart, penguin);
            Cut(_hit);
        }

        /// <summary>progress는 길의 어디쯤인지(0~1).</summary>
        public void Slide(Vector2 penguin, float progress) =>
            SetBase(CameraShot.Lerp(_slideStart, _slideEnd, progress), penguin);

        /// <summary>점프대를 타는 중. thrill은 화면에서의 빠르기(0~1).</summary>
        public void Ride(Vector2 penguin, float thrill) => SetBase(CameraShot.Lerp(_climb, _plunge, thrill), penguin);

        /// <summary>루프나 끊어진 다리에 들어섰다.</summary>
        public void Span() => Cut(_loop);

        /// <summary>대포를 지나는 순간.</summary>
        public void Cannon() => Cut(_cannon);

        /// <summary>점프대를 만드는 동안 box(카메라가 제자리일 때의 좌표)가 다 보이게 물러난다. 다 담지 못하면 가장 멀리서 본다. 그때 점프대를 볼 수 있는 자리를 돌려준다(가로 길이, 가장 낮은 높이와 가장 높은 높이).</summary>
        public Rect Survey(Rect box)
        {
            const float Step = 0.05f;
            var zoom = 1f;
            while (zoom < _camera.Farthest
                && (_camera.Measure(zoom, _surveyTop).x < box.width + _surveyMargin * 2 || _camera.Measure(zoom, _surveyTop).y < box.yMax))
            {
                zoom += Step;
            }

            zoom = Mathf.Min(zoom, _camera.Farthest);
            SetBase(new CameraShot(zoom, 0, _surveySeconds), Vector2.zero);
            var top = _camera.Measure(zoom, _surveyTop);
            var low = _camera.Measure(zoom, _surveyLow).y;
            return new Rect(0, low, top.x, top.y - low);
        }

        /// <summary>나는 중. speed는 화면에서의 빠르기(0~1), left는 땅에 닿기까지 남은 시간(초).</summary>
        public void Fly(Vector2 penguin, float speed, bool climbing, float left)
        {
            _flown += Time.deltaTime;
            if (climbing)
            {
                _climbed += Time.deltaTime;
            }
            else if (_climbed > 0)
            {
                if (_climbed > _apexClimb && left > _apexLeft)
                {
                    Cut(_apex);
                }

                _climbed = 0;
            }

            if (!climbing && left < _diveLeft)
            {
                _hold = 0; // 꽂히는 순간을 놓치지 않는다
                SetBase(_dive, penguin);
                return;
            }

            var shot = CameraShot.Lerp(_slow, _fast, speed);
            shot.Zoom += _sway * Mathf.Sin(_flown * 2 * Mathf.PI / _swaySeconds);
            SetBase(!climbing && left < _aimLeft ? _aim : shot, penguin);
        }

        public void Jet() => Cut(_apex);

        public void Zone() => Cut(_zone);

        public void Land(Vector2 penguin)
        {
            SetBase(_stuck, penguin);
            Cut(_land);
        }

        /// <summary>신기록. 색종이가 보이게 물러난다.</summary>
        public void Record() => _base = _record;

        private void SetBase(CameraShot shot, Vector2 penguin)
        {
            _base = shot;
            _subject = penguin;
            _playing = true;
        }

        private void Cut(CameraShot shot)
        {
            _moment = shot;
            _hold = shot.Hold;
        }

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            _hold -= Time.deltaTime;
            var shot = _hold > 0 ? _moment : _base;
            if (shot.Zoom < 1)
            {
                shot.Zoom = Mathf.Lerp(shot.Zoom, 1, _bulkRoom * _bulk);
            }

            _camera.Frame(shot, _subject);
        }
    }
}
