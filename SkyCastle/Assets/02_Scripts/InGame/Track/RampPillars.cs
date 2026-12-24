using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace SkyCastle.InGame
{
    /// <summary>높이 올라간 점프대를 땅에서 받치는 얼음 기둥.</summary>
    public sealed class RampPillars : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _prefab;
        [Tooltip("기둥 사이의 가로 간격과, 기둥을 세우는 가장 낮은 높이(유닛)")]
        [SerializeField] private float _spacing = 2.4f;
        [SerializeField] private float _lowest = 1.4f;
        [Tooltip("펭귄이 지나는 선에서 기둥 위 끝까지, 가장 낮은 길에서 기둥 아래 끝까지의 거리(유닛)")]
        [SerializeField] private float _top = 0.8f;
        [SerializeField] private float _foot = 0.6f;

        private readonly List<SpriteRenderer> _active = new List<SpriteRenderer>();
        private ObjectPool<SpriteRenderer> _pool;

        private void Awake() => _pool = new ObjectPool<SpriteRenderer>(
            () => Instantiate(_prefab, transform),
            pillar => pillar.gameObject.SetActive(true),
            pillar => pillar.gameObject.SetActive(false));

        /// <summary>curve의 아래에 기둥을 다시 세운다. floor는 길이 내려갈 수 있는 가장 낮은 높이.</summary>
        public void Draw(RampCurve curve, float floor)
        {
            foreach (var pillar in _active)
            {
                _pool.Release(pillar);
            }

            _active.Clear();
            var points = curve.Points;
            var next = points.Count > 0 ? points[0].x + _spacing * 0.5f : 0;
            for (var i = 1; i < points.Count; i++)
            {
                if (points[i].x < next || curve.IsLoop(i) || curve.IsBroken(i))
                {
                    continue;
                }

                next = points[i].x + _spacing;
                if (points[i].y - floor < _lowest)
                {
                    continue;
                }

                var bottom = floor - _foot;
                var height = points[i].y - _top - bottom;
                var pillar = _pool.Get();
                pillar.transform.localPosition = new Vector3(points[i].x, bottom + height / 2, 0);
                pillar.size = new Vector2(pillar.size.x, height);
                _active.Add(pillar);
            }
        }
    }
}
