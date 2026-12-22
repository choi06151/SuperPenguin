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
        [Tooltip("이 레벨에서 가장 커진다")]
        [SerializeField] private int _maxLevel = 40;
        [Tooltip("밥을 끝까지 먹었을 때의 몸집(옆으로, 위로)")]
        [SerializeField] private Vector2 _maxBody = new Vector2(1.75f, 1.3f);

        private Sprite _shown;
        private int _gear = -1;
        private int _weight = -1;
        private bool _lying;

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

        /// <summary>엎드린 자세에서는 옆구리가 위쪽이라 살찌는 방향도 바꾼다.</summary>
        private void ApplyBody()
        {
            var body = Vector2.Lerp(Vector2.one, _maxBody, Mathf.Clamp01((float)_weight / _maxLevel));
            _pop.SetScale(_lying ? new Vector2(body.y, body.x) : body);
        }

        private void LateUpdate()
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
