using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>거리 1등만 입는 슈퍼 펭귄 차림. 금빛 망토와 가면을 쓰고, 자리가 겹치는 원래 장비는 가린다.</summary>
    public sealed class SuperLook : MonoBehaviour
    {
        [SerializeField] private GameObject[] _gear;
        [Tooltip("슈퍼 펭귄일 때 그리지 않는 원래 장비(망토 등)")]
        [SerializeField] private SpriteRenderer[] _covered;
        [SerializeField] private PopEffect _pop;

        public void Show(bool super)
        {
            foreach (var item in _gear)
            {
                item.SetActive(super);
            }

            foreach (var item in _covered)
            {
                item.enabled = !super;
            }

            _pop.Play();
        }
    }
}
