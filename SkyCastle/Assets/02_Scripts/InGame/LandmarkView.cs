using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>땅에 서 있는 기물 하나(선인장, 이글루 등). 원점이 땅에 닿는 곳이다.</summary>
    public sealed class LandmarkView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private PopEffect _pop;
        [Tooltip("땅에 묻히는 깊이(유닛)")]
        [SerializeField] private float _sink = 0.12f;
        [Tooltip("그리는 순서: 평소(펭귄 뒤) / 펭귄이 박혀 있을 때(펭귄 앞)")]
        [SerializeField] private int _order = -4;
        [SerializeField] private int _frontOrder = 12;

        public void Show(Sprite sprite, Vector2 ground)
        {
            transform.localPosition = ground;
            gameObject.SetActive(true);
            if (_renderer.sprite == sprite)
            {
                return;
            }

            _renderer.sprite = sprite;
            _renderer.transform.localPosition = new Vector3(0, sprite.bounds.extents.y - _sink, 0);
        }

        public void Hide() => gameObject.SetActive(false);

        public void Pop() => _pop.Play();

        /// <summary>펭귄이 박혀 있는 동안 펭귄 앞에 그려서 머리를 가린다.</summary>
        public void Swallow(bool stuck) => _renderer.sortingOrder = stuck ? _frontOrder : _order;
    }
}
