using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>땅이나 기물에 머리부터 꽂히는 순간. 꽂힌 뒤 빠져나오는 연기는 LandingAct가 잇는다.</summary>
    public sealed class TouchdownAct : MonoBehaviour
    {
        [SerializeField] private Transform _penguin;
        [SerializeField] private SpriteFrameAnimator _animator;
        [SerializeField] private PopEffect _pop;
        [SerializeField] private PenguinGear _gear;
        [SerializeField] private StageScroll _scroll;
        [SerializeField] private Scenery _scenery;
        [SerializeField] private RegionGround _ground;
        [SerializeField] private SplashEffect _splash;
        [SerializeField] private StageEffects _effects;
        [Tooltip("땅에 꽂힐 때 펭귄이 얼음 속으로 박히는 깊이(유닛)")]
        [SerializeField] private float _stickDepth = 0.25f;
        [Tooltip("가장 빠르게 떨어졌을 때 박히는 깊이(유닛)")]
        [SerializeField] private float _deepStick = 0.5f;
        [Tooltip("머리부터 꽂혔을 때의 기울기(도)와 땅에서 발끝까지의 높이(유닛)")]
        [SerializeField] private float _stuckAngle = -165f;
        [SerializeField] private float _stuckHeight = 1.05f;
        [Tooltip("기물에는 땅보다 이만큼 얕게 박힌다(유닛). 뾰족한 기물 뒤에 숨은 것처럼 보이지 않게 한다")]
        [SerializeField] private float _propRise = 0.38f;
        [Tooltip("처박힌 구멍과, 구멍이 지평선보다 아래에 있는 거리(유닛)")]
        [SerializeField] private LandHole _hole;
        [SerializeField] private float _holeDrop = 0.4f;
        [Tooltip("꽂힌 뒤 빠져나오는 연기와, 빠져나와 서는 자리가 구멍보다 앞(아래)인 거리(유닛)")]
        [SerializeField] private LandingAct _landing;
        [SerializeField] private float _standDrop = 0.7f;
        [Tooltip("출발대에서 이만큼(유닛)보다 가까이 떨어지면 왼쪽 구경꾼은 오지 않는다. 슬라이드와 겹친다")]
        [SerializeField] private float _crowdRoom = 14f;

        private Vector3 _stand; // 빠져나와 설 자리

        /// <summary>구멍과 물보라, 구경꾼을 치운다.</summary>
        public void Clear()
        {
            _splash.gameObject.SetActive(false);
            _hole.Close();
            _landing.Clear();
        }

        /// <summary>떨어지던 방향 그대로 x에 꽂힌다. 그 자리에 기물이 있으면 기물에 꽂히고 이름을 돌려준다. region은 그 지역의 그림 번호.</summary>
        public string Land(float x, int region)
        {
            _ground.SetRegion(region);
            _scroll.MoveTo(new Vector2(Mathf.Max(0, x - _scroll.FlightSpot.x), 0));
            var isOnProp = _ground.TryHit(x, out var spot, out var landmark);
            if (!isOnProp)
            {
                spot = new Vector2(x, _scroll.GroundY);
            }

            var screen = new Vector3(spot.x - _scroll.Offset.x, spot.y - (isOnProp ? 0 : _holeDrop), 0);
            _stand = screen + Vector3.down * (isOnProp ? 0 : _standDrop);
            // 머리부터 꽂혀 발만 버둥거린다.
            var height = _stuckHeight + (isOnProp ? _propRise : 0) - Mathf.Lerp(_stickDepth, _deepStick, _effects.Speed);
            _penguin.SetPositionAndRotation(screen + Vector3.up * height, Quaternion.Euler(0, 0, _stuckAngle));
            _animator.Cut("stuck");
            if (!isOnProp)
            {
                _hole.Open(screen, _ground.IsSea, _gear.Bulk);
            }

            _scenery.ResetSky();
            _splash.Play(screen, _ground.IsSea);
            _pop.SetStretch(0);
            _pop.Play();
            _effects.Land(screen);
            return landmark;
        }

        /// <summary>꽂힌 자세에서 빠져나온다. fromSlide는 출발대에서 떨어진 거리(유닛)이고, 가까우면 구경꾼이 한 마리만 온다.</summary>
        public void Recover(bool isRecord, float fromSlide) =>
            _landing.Play(_stand, _scroll.GroundY, isRecord, fromSlide > _crowdRoom ? 2 : 1);
    }
}
