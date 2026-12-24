using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 지나가는 지역의 땅과 기물. 지역이 바뀌면 다음 땅이 겹쳐 나타나고, 기물은 일정한 칸마다 하나씩 서 있다.
    /// 기물 자리는 식으로 정해지므로 아무리 멀리 날아가도 화면에 보이는 몇 개만 그린다.
    /// </summary>
    public sealed class RegionGround : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _ground;
        [Tooltip("다음 지역의 땅. 다 나타나면 _ground가 이어받는다")]
        [SerializeField] private SpriteRenderer _next;
        [SerializeField] private RegionArt[] _regions;
        [SerializeField] private LandmarkView[] _landmarks;
        [SerializeField] private SpriteRenderer[] _splashDrops;
        [SerializeField] private float _fadeSeconds = 0.35f;
        [Tooltip("기물 사이의 간격(유닛)과 칸 안에서 흔들리는 폭")]
        [SerializeField] private float _spacing = 6.5f;
        [SerializeField] private float _jitter = 1.6f;
        [Tooltip("이 x보다 왼쪽(발사대 근처)에는 기물이 없다")]
        [SerializeField] private float _firstX = 9f;
        [Tooltip("기물 가운데에서 이 거리 안에 떨어지면 꽂힌 것으로 본다")]
        [SerializeField] private float _hitWidth = 1f;
        [Tooltip("화면 가운데에서 이 거리 밖의 기물은 그리지 않는다")]
        [SerializeField] private float _viewWidth = 8f;
        [SerializeField] private float _groundY = -2.9f;
        [Tooltip("첫 지역(바다)에서 물결이 오르내리는 폭(유닛)과 빠르기")]
        [SerializeField] private float _waveHeight = 0.07f;
        [SerializeField] private float _waveSpeed = 1.8f;

        private int _region;
        private int _seed;
        private float _phase; // 칸 전체를 미는 거리. 없으면 칸 사이에 기물이 절대 서지 않는 자리가 생긴다
        private float _cameraX;
        private float _seaY;
        private float _wave;

        private void Awake() => _seaY = _ground.transform.localPosition.y;

        private RegionArt Region => _regions[_region];

        /// <summary>지금 지역이 바다인가.</summary>
        public bool IsSea => _region == 0;

        /// <summary>첫 지역으로 되돌리고 기물 자리를 새로 정한다.</summary>
        public void ResetGround()
        {
            _region = 0;
            _seed = Random.Range(0, 10000);
            _phase = Random.Range(0, _spacing);
            Release();
            _ground.sprite = Region.Ground;
            _next.gameObject.SetActive(false);
            TintSplash();
            Follow(0);
        }

        /// <summary>지금 날고 있는 지역. 바뀌면 땅과 기물이 바뀐다.</summary>
        public void SetRegion(int region)
        {
            region = Mathf.Clamp(region, 0, _regions.Length - 1);
            if (region == _region)
            {
                return;
            }

            if (_next.gameObject.activeSelf)
            {
                _ground.sprite = Region.Ground; // 앞선 전환이 끝나기 전에 또 바뀌었다
            }

            _region = region;
            _next.sprite = Region.Ground;
            _next.color = new Color(1, 1, 1, 0);
            _next.gameObject.SetActive(true);
            TintSplash();
            Follow(_cameraX);
        }

        /// <summary>카메라가 cameraX에 있을 때 보이는 기물만 놓는다.</summary>
        public void Follow(float cameraX)
        {
            _cameraX = cameraX;
            var cell = Mathf.FloorToInt((cameraX - _viewWidth - _phase) / _spacing);
            foreach (var landmark in _landmarks)
            {
                var x = LandmarkX(cell++);
                if (x < _firstX || Mathf.Abs(x - cameraX) > _viewWidth)
                {
                    landmark.Hide();
                    continue;
                }

                landmark.Show(Region.Landmark, new Vector2(x, _groundY));
            }
        }

        /// <summary>x에 떨어진 펭귄이 기물에 꽂혔는지. 꽂혔으면 꽂히는 자리(땅 기준 좌표)와 이름을 준다.</summary>
        public bool TryHit(float x, out Vector2 spot, out string landmarkName)
        {
            spot = default;
            landmarkName = null;
            var center = Mathf.FloorToInt((x - _phase) / _spacing);
            for (var cell = center - 1; cell <= center + 1; cell++)
            {
                var landmarkX = LandmarkX(cell);
                if (landmarkX < _firstX || Mathf.Abs(landmarkX - x) > _hitWidth)
                {
                    continue;
                }

                spot = new Vector2(landmarkX, _groundY + Region.HitHeight);
                landmarkName = Region.LandmarkName;
                foreach (var landmark in _landmarks)
                {
                    if (landmark.gameObject.activeSelf && Mathf.Abs(landmark.transform.localPosition.x - landmarkX) < 0.01f)
                    {
                        landmark.Pop();
                        landmark.Swallow(true);
                    }
                }

                return true;
            }

            return false;
        }

        /// <summary>기물에 박혔던 펭귄이 빠져나왔다.</summary>
        public void Release()
        {
            foreach (var landmark in _landmarks)
            {
                landmark.Swallow(false);
            }
        }

        private float LandmarkX(int cell)
        {
            var noise = Mathf.Repeat(Mathf.Sin((cell + _seed) * 12.9898f) * 43758.547f, 1);
            return _phase + (cell + 0.5f) * _spacing + (noise * 2 - 1) * _jitter;
        }

        private void TintSplash()
        {
            foreach (var drop in _splashDrops)
            {
                drop.color = Region.Splash;
            }
        }

        private void Update()
        {
            _wave = Mathf.MoveTowards(_wave, _region == 0 ? _waveHeight : 0, 0.3f * Time.deltaTime); // 땅은 출렁이지 않는다
            var sea = _ground.transform.localPosition;
            sea.y = _seaY + _wave * Mathf.Sin(Time.time * _waveSpeed);
            _ground.transform.localPosition = sea;
            if (!_next.gameObject.activeSelf)
            {
                return;
            }

            var alpha = _next.color.a + Time.deltaTime / _fadeSeconds;
            _next.color = new Color(1, 1, 1, Mathf.Clamp01(alpha));
            if (alpha >= 1)
            {
                _ground.sprite = Region.Ground;
                _next.gameObject.SetActive(false);
            }
        }
    }
}
