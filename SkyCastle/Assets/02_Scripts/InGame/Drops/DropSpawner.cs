using System;
using SkyCastle.Domain;
using SkyCastle.Shared;
using UnityEngine;
using UnityEngine.Pool;
using Random = UnityEngine.Random;

namespace SkyCastle.InGame
{
    /// <summary>낙하물을 풀에서 꺼내 떨군다. 범위는 씬의 사각형으로 정한다.</summary>
    public sealed class DropSpawner : MonoBehaviour
    {
        private const int MaxVisible = 12;

        [SerializeField] private FallingDrop _prefab;
        [SerializeField] private NamedSprite[] _sprites;
        [SerializeField] private RectTransform _spawnArea;
        [SerializeField] private RectTransform[] _groundAreas;
        [SerializeField] private float _headSpread = 60;

        private IStageStats _stats;
        private StudentHead _head;
        private ObjectPool<FallingDrop> _pool;

        public event Action<FallingDrop> Landed;

        public void Initialize(IStageStats stats, StudentHead head)
        {
            _stats = stats;
            _head = head;
            _pool = new ObjectPool<FallingDrop>(Create,
                x => x.gameObject.SetActive(true),
                x => x.gameObject.SetActive(false), defaultCapacity: 40);
        }

        /// <summary>개수가 많으면 일부만 그리고 값을 합친다.</summary>
        public void Spawn(int count, bool fromPunch)
        {
            var visible = Mathf.Min(count, MaxVisible);
            var weight = count / (float)visible;
            for (var i = 0; i < visible; i++)
            {
                var definition = _stats.RollDrop();
                var hitsHead = _stats.RollHeadHit();
                var target = hitsHead
                    ? transform.InverseTransformPoint(_head.TopPosition)
                      + new Vector3(Random.Range(-_headSpread, _headSpread), 0)
                    : RandomPoint(PickGroundArea());
                _pool.Get().Launch(definition, SpriteOf(definition.Id), RandomPoint(_spawnArea), target, hitsHead,
                    fromPunch, weight, i * 0.03f);
            }
        }

        // 넓은 곳에 더 자주 떨어진다
        private RectTransform PickGroundArea()
        {
            var total = 0f;
            foreach (var area in _groundAreas)
            {
                total += area.rect.width;
            }

            var roll = Random.value * total;
            foreach (var area in _groundAreas)
            {
                roll -= area.rect.width;
                if (roll <= 0)
                {
                    return area;
                }
            }

            return _groundAreas[0];
        }

        private Vector3 RandomPoint(RectTransform area)
        {
            var rect = area.rect;
            var local = new Vector3(Random.Range(rect.xMin, rect.xMax), Random.Range(rect.yMin, rect.yMax));
            return transform.InverseTransformPoint(area.TransformPoint(local));
        }

        private Sprite SpriteOf(string id)
        {
            foreach (var entry in _sprites)
            {
                if (entry.Id == id)
                {
                    return entry.Sprite;
                }
            }

            return _sprites[0].Sprite; // 그림이 아직 없는 새 낙하물
        }

        private FallingDrop Create()
        {
            var drop = Instantiate(_prefab, transform);
            drop.Initialize(x =>
            {
                Landed?.Invoke(x);
                _pool.Release(x);
            });
            return drop;
        }
    }
}
