using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>밥 먹이기를 살 때마다 물고기가 펭귄 입으로 날아든다.</summary>
    public sealed class MealEffect : MonoBehaviour
    {
        [SerializeField] private Transform _mouth;
        [SerializeField] private SpriteRenderer _food;
        [Tooltip("입에서 이만큼 떨어진 곳에서 날아온다")]
        [SerializeField] private Vector2 _from = new Vector2(2.2f, 1.4f);
        [SerializeField] private float _hopHeight = 1.2f;
        [SerializeField] private float _seconds = 0.35f;

        private float _time = float.MaxValue;

        public void Play()
        {
            _time = 0;
            _food.enabled = true;
        }

        private void LateUpdate()
        {
            if (!_food.enabled)
            {
                return;
            }

            _time += Time.deltaTime;
            var t = Mathf.Clamp01(_time / _seconds);
            var offset = Vector2.Lerp(_from, Vector2.zero, t);
            offset.y += _hopHeight * 4 * t * (1 - t);
            _food.transform.position = _mouth.position + (Vector3)offset;
            _food.transform.rotation = Quaternion.Euler(0, 0, 200 * t);
            _food.transform.localScale = Vector3.one * Mathf.Lerp(1, 0.4f, t * t);
            if (t >= 1)
            {
                _food.enabled = false;
            }
        }
    }
}
