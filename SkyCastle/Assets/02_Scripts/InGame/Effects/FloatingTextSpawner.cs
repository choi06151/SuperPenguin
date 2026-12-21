using UnityEngine;
using UnityEngine.Pool;

namespace SkyCastle.InGame
{
    public sealed class FloatingTextSpawner : MonoBehaviour
    {
        private const int MaxActive = 30;

        [SerializeField] private FloatingText _prefab;

        private ObjectPool<FloatingText> _pool;

        public void Show(string message, Vector3 worldPosition, Color color)
        {
            if (_pool.CountActive <= MaxActive)
            {
                _pool.Get().Show(message, worldPosition, color);
            }
        }

        private void Awake()
        {
            _pool = new ObjectPool<FloatingText>(Create,
                x => x.gameObject.SetActive(true),
                x => x.gameObject.SetActive(false), defaultCapacity: 40);
        }

        private FloatingText Create()
        {
            var floating = Instantiate(_prefab, transform);
            floating.Initialize(x => _pool.Release(x));
            return floating;
        }
    }
}
