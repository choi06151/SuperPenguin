using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>펭귄이 걸치거나 함께 다니는 것들(장비, 날개, 제트 팩, 풍선, 순풍 구름, 구름 도약대)을 한꺼번에 다룬다.</summary>
    public sealed class PenguinGear : MonoBehaviour
    {
        [SerializeField] private PenguinOutfit _outfit;
        [SerializeField] private WingFlapper _wings;
        [Tooltip("강화 상품의 외관: 날개·제트 팩·순풍 구름·복주머니")]
        [SerializeField] private UpgradeLook[] _looks;
        [SerializeField] private WindBuddy _wind;
        [SerializeField] private CloudPad _pad;
        [SerializeField] private Flicker _jet;
        [SerializeField] private BalloonBunch _balloons;
        [Tooltip("제트 팩이 한 번 불을 뿜는 모습을 보여 주는 시간(초)")]
        [SerializeField] private float _jetShow = 1.1f;

        /// <summary>몸집(0~1).</summary>
        public float Bulk => _outfit.Bulk;

        /// <summary>강화 레벨에 맞게 입히고 출발 전 모습으로 되돌린다.</summary>
        public void Dress(IUpgradeLevels levels)
        {
            _outfit.Show(levels.UpgradeLevel("body"), levels.UpgradeLevel("flap"));
            foreach (var look in _looks)
            {
                look.Show(levels.UpgradeLevel(look.Id));
            }

            _pad.Hide();
            _jet.Stop();
            _outfit.Settle();
            _balloons.Show(0);
            _wings.Spread(false);
        }

        /// <summary>순풍 구름이 펭귄 곁에서 쉰다. 펭귄을 옮긴 뒤에 부른다.</summary>
        public void RestWind() => _wind.Rest();

        /// <summary>화면을 옮겨 둔 동안은 순풍 구름도 숨긴다.</summary>
        public void SetVisible(bool visible) => _wind.SetVisible(visible);

        /// <summary>날아오른다.</summary>
        public void TakeOff(int balloons)
        {
            _wings.Spread(true);
            _outfit.Fly(true);
            _wind.Follow();
            _balloons.Show(balloons);
        }

        /// <summary>땅에 꽂혔다. 걸친 것을 접고 감춘다.</summary>
        public void Stow()
        {
            _wings.Spread(false);
            _outfit.Glide(false);
            _outfit.Fly(false);
            _outfit.Tuck(true);
            _balloons.Show(0);
            _wind.Rest();
            _jet.Stop();
        }

        public void Flap() => _wings.Flap();

        public void Glide(bool gliding) => _outfit.Glide(gliding);

        public void FireJet() => _jet.Play(_jetShow);

        /// <summary>순풍 구름이 훅 분다.</summary>
        public void Puff() => _wind.Puff();

        /// <summary>구름 도약대가 ground에서 튕겨 준다.</summary>
        public void Bounce(Vector3 ground) => _pad.Bounce(ground);

        /// <summary>풍선이 끌려온다. speed는 화면에서 얼마나 빠른가(0~1).</summary>
        public void TrailBalloons(float speed) => _balloons.Follow(speed);
    }
}
