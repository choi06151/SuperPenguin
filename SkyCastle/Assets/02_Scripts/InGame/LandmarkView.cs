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
    }
}
