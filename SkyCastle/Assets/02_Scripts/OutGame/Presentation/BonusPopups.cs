using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace SkyCastle.Presentation
{
    /// <summary>펭귄 옆에 보너스가 적힌 종이를 붙인다. 잇달아 나오면 먼저 나온 것을 위로 민다.</summary>
    public sealed class BonusPopups : MonoBehaviour
    {
        [SerializeField] private BonusPopup _prefab;
        [Tooltip("글씨가 따라붙을 펭귄")]
        [SerializeField] private Transform _target;
        [SerializeField] private Camera _camera;
        [Tooltip("펭귄에서 글씨 왼쪽 아래까지의 거리")]
        [SerializeField] private Vector2 _offset = new Vector2(90, 120);
        [Tooltip("화면 가장자리와의 간격, 글씨끼리의 간격")]
        [SerializeField] private float _margin = 40f;
        [SerializeField] private float _spacing = 12f;

        [Tooltip("한꺼번에 보이는 글씨 수. 넘으면 가장 먼저 나온 것부터 지운다")]
        [SerializeField] private int _most = 4;
        [Tooltip("화면 위에서 이만큼은 거리·지역 표시 자리라 글씨가 올라가지 않는다")]
        [SerializeField] private float _ceiling = 600f;

        private readonly List<BonusPopup> _active = new List<BonusPopup>();
        private ObjectPool<BonusPopup> _pool;

        private void Awake() => _pool = new ObjectPool<BonusPopup>(
            () => Instantiate(_prefab, transform),
            popup => popup.gameObject.SetActive(true),
            popup => popup.gameObject.SetActive(false));

        public void Show(string text, Color paper)
        {
            if (_active.Count >= _most)
            {
                _pool.Release(_active[0]);
                _active.RemoveAt(0);
            }

            var popup = _pool.Get();
            popup.SetText(text, paper);
            var size = popup.Size;
            popup.Begin(Beside(size, popup.Rise));
            var top = popup.Top;
            for (var i = _active.Count - 1; i >= 0; i--) // 나중 것부터 차례로 밀어 올린다
            {
                _active[i].PushAbove(top + _spacing);
                top = _active[i].Top;
                if (top > Ceiling)
                {
                    _pool.Release(_active[i]);
                    _active.RemoveAt(i);
                }
            }

            _active.Add(popup);
        }

        public void Clear()
        {
            foreach (var popup in _active)
            {
                _pool.Release(popup);
            }

            _active.Clear();
        }

        private float Ceiling => ((RectTransform)transform).rect.yMax - _ceiling;

        /// <summary>펭귄 오른쪽 위에서 글씨 가운데가 올 자리. 화면을 넘으면 안쪽으로 당긴다.</summary>
        private Vector2 Beside(Vector2 size, float rise)
        {
            var area = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, _camera.WorldToScreenPoint(_target.position), null, out var point);
            var center = point + _offset + size / 2;
            var room = Mathf.Max(0, area.rect.width / 2 - _margin - size.x / 2);
            return new Vector2(Mathf.Clamp(center.x, area.rect.center.x - room, area.rect.center.x + room), Mathf.Min(center.y, Ceiling - rise - size.y / 2));
        }

        private void Update()
        {
            for (var i = _active.Count - 1; i >= 0; i--)
            {
                if (!_active[i].Tick())
                {
                    _pool.Release(_active[i]);
                    _active.RemoveAt(i);
                }
            }
        }
    }
}
