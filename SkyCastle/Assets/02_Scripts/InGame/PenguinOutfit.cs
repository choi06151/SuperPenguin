using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>강화에 따른 펭귄 외관. 밥을 먹으면 뚱뚱해지고, 날갯짓을 연습하면 비행 장비가 하나씩 늘고 날개가 커진다. 장비는 지금 그림(자세)의 머리·목·몸통을 따라간다.</summary>
    public sealed class PenguinOutfit : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private PopEffect _pop;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _neck;
        [SerializeField] private Transform _torso;
        [SerializeField] private OutfitPose[] _poses;
        [SerializeField] private OutfitItem[] _items;
        [SerializeField] private WingFlapper _wings;
        [SerializeField] private MealEffect _meal;
        [Tooltip("등에 멘 날개의 축과 각도: 접고 서 있을 때, 엎드려 날 때, 활짝 펴고 활공할 때")]
        [SerializeField] private Transform _glider;
        [SerializeField] private float _gliderFold = -45f;
        [SerializeField] private float _gliderSweep = 65f;
        [SerializeField] private float _gliderSpread = 20f;
        [Tooltip("활공할 때 날개가 커지는 배율과 펴고 접는 빠르기(1초에 바뀌는 비율)")]
        [SerializeField] private float _gliderGrow = 1.7f;
        [SerializeField] private float _gliderSpeed = 5f;
        [Tooltip("이 레벨에서 가장 커진다")]
        [SerializeField] private int _maxLevel = 40;
        [Tooltip("밥을 끝까지 먹었을 때의 몸집(옆으로, 위로)")]
        [SerializeField] private Vector2 _maxBody = new Vector2(1.75f, 1.3f);

        [Header("비행 중")]
        [Tooltip("나는 동안 펭귄이 커지는 배율과 커지고 작아지는 시간(초). 카메라가 물러나도 펭귄이 보이게 한다")]
        [SerializeField] private float _flightSize = 1.35f;
        [SerializeField] private float _flightSeconds = 0.4f;
        [Tooltip("흰 테두리를 두르는 그림(몸과 날개)과 두께(px). 검은 몸이 어두운 하늘과 장비에 묻히지 않게 한다")]
        [SerializeField] private SpriteRenderer[] _outlined;
        [SerializeField] private float _outline = 9f;

        [Tooltip("거꾸로 꽂혀 있는 동안 감추는 것(복주머니). 땅 밑으로 비어져 나온다")]
        [SerializeField] private Renderer[] _buried;

        private static readonly int OutlineId = Shader.PropertyToID("_Outline");

        private MaterialPropertyBlock _block;
        private float _aloft; // 0 땅, 1 비행 중
        private bool _flying;
        private bool _tucked;
        private Sprite _shown;
        private int _gear = -1;
        private int _weight = -1;
        private bool _lying;
        private bool _gliding;
        private float _open;

        /// <summary>몸집과 장비가 얼마나 커졌는가(0~1).</summary>
        public float Bulk => Mathf.Clamp01((float)Mathf.Max(_weight, _gear) / _maxLevel);

        /// <summary>weight: 밥 먹이기 레벨, gear: 날갯짓 연습 레벨.</summary>
        public void Show(int weight, int gear)
        {
            var ate = _weight >= 0 && weight > _weight;
            var trained = _gear >= 0 && gear > _gear;
            _weight = weight;
            if (gear != _gear)
            {
                _gear = gear;
                foreach (var item in _items)
                {
                    item.Object.SetActive(gear >= item.Level);
                }

                _wings.SetSize((float)gear / _maxLevel);
            }

            ApplyBody();
            if (ate)
            {
                _meal.Play();
            }

            if (ate || trained)
            {
                _pop.Play();
            }
        }

        /// <summary>날개를 활짝 펴고 활공한다(true) / 접는다(false).</summary>
        public void Glide(bool gliding) => _gliding = gliding;

        /// <summary>날아올랐다(true) / 땅에 닿았다(false).</summary>
        public void Fly(bool flying) => _flying = flying;

        /// <summary>등에 멘 날개와 복주머니를 쏙 감춘다. 거꾸로 꽂혀 있을 때 몸을 가리거나 땅 밑으로 나오지 않게 한다.</summary>
        public void Tuck(bool tucked)
        {
            _tucked = tucked;
            foreach (var item in _buried)
            {
                item.enabled = !tucked;
            }

            ApplyAloft();
        }

        /// <summary>바로 땅에 선 모습으로 되돌린다.</summary>
        public void Settle()
        {
            _flying = _gliding = false;
            _aloft = 0;
            Tuck(false);
        }

        private void ApplyAloft()
        {
            ApplyBody();
            _block = _block ?? new MaterialPropertyBlock();
            foreach (var item in _outlined)
            {
                item.GetPropertyBlock(_block);
                _block.SetFloat(OutlineId, _outline * (_tucked ? 1 : _aloft));
                item.SetPropertyBlock(_block);
            }
        }

        /// <summary>엎드린 자세에서는 옆구리가 위쪽이라 살찌는 방향도 바꾼다.</summary>
        private void ApplyBody()
        {
            var body = Vector2.Lerp(Vector2.one, _maxBody, Mathf.Clamp01((float)_weight / _maxLevel)) * Mathf.Lerp(1, _flightSize, _aloft);
            _pop.SetScale(_lying ? new Vector2(body.y, body.x) : body);
        }

        private void LateUpdate()
        {
            FollowPose();
            var aloft = Mathf.MoveTowards(_aloft, _flying ? 1 : 0, Time.deltaTime / _flightSeconds);
            if (aloft != _aloft)
            {
                _aloft = aloft;
                ApplyAloft();
            }

            _open = Mathf.MoveTowards(_open, _gliding ? 1 : 0, _gliderSpeed * Time.deltaTime);
            _glider.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(_lying ? _gliderSweep : _gliderFold, _lying ? _gliderSweep + _gliderSpread : _gliderSpread, _open));
            var size = _tucked ? 0 : Mathf.Lerp(1, _gliderGrow, _open);
            _glider.localScale = new Vector3(size, size, 1);
        }

        private void FollowPose()
        {
            if (_renderer.sprite == _shown)
            {
                return;
            }

            _shown = _renderer.sprite;
            foreach (var pose in _poses)
            {
                if (pose.Frame == _shown)
                {
                    Attach(_head, pose.Head);
                    Attach(_neck, pose.Neck);
                    Attach(_torso, pose.Torso);
                    _lying = Mathf.Abs(pose.Torso.z) > 45;
                    ApplyBody();
                    return;
                }
            }
        }

        private static void Attach(Transform anchor, Vector3 pose) =>
            anchor.SetLocalPositionAndRotation(new Vector3(pose.x, pose.y, 0), Quaternion.Euler(0, 0, pose.z));
    }
}
