using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;
using UnityEngine.Pool;

namespace SkyCastle.InGame
{
    /// <summary>슬라이드 위 배치 격자. 화면 좌표를 칸으로 바꾸고, 붙인 파츠 그림을 그린다.</summary>
    public sealed class BuildBoard : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [Tooltip("격자 왼쪽 아래 모서리가 원점인 오브젝트. 슬라이드 아래에 둬서 비행 중 함께 지나간다")]
        [SerializeField] private Transform _gridRoot;
        [SerializeField] private Vector2Int _size = new Vector2Int(10, 5);
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private GameObject _guide;
        [SerializeField] private SpriteRenderer _cursor;
        [SerializeField] private SpriteRenderer _partPrefab;
        [SerializeField] private PartArt[] _arts;
        [SerializeField] private Color _freeColor = new Color(0.4f, 1f, 0.5f, 0.55f);
        [SerializeField] private Color _blockedColor = new Color(1f, 0.35f, 0.3f, 0.55f);

        private readonly List<SpriteRenderer> _active = new List<SpriteRenderer>();
        private ObjectPool<SpriteRenderer> _pool;

        private void Awake()
        {
            _pool = new ObjectPool<SpriteRenderer>(
                () => Instantiate(_partPrefab, _gridRoot),
                part => part.gameObject.SetActive(true),
                part => part.gameObject.SetActive(false));
            Show(false);
        }

        /// <summary>배치 모드에서만 격자 안내선을 보여 준다.</summary>
        public void Show(bool visible)
        {
            _guide.SetActive(visible);
            if (!visible)
            {
                HideCursor();
            }
        }

        public bool TryGetCell(Vector2 screenPoint, out PartCell cell)
        {
            var world = _camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, Mathf.Abs(_camera.transform.position.z)));
            var local = _gridRoot.InverseTransformPoint(world);
            var x = Mathf.FloorToInt(local.x / _cellSize);
            var y = Mathf.FloorToInt(local.y / _cellSize);
            cell = new PartCell(x, y);
            return x >= 0 && y >= 0 && x < _size.x && y < _size.y;
        }

        /// <summary>끌고 있는 파츠가 지나가는 칸을 초록(놓을 수 있음)·빨강(못 놓음)으로 보여 준다.</summary>
        public void Hover(PartCell cell, bool placeable)
        {
            _cursor.gameObject.SetActive(true);
            _cursor.color = placeable ? _freeColor : _blockedColor;
            _cursor.transform.localPosition = CellCenter(cell);
        }

        public void HideCursor() => _cursor.gameObject.SetActive(false);

        public void Draw(SlideLayout layout)
        {
            foreach (var part in _active)
            {
                _pool.Release(part);
            }

            _active.Clear();
            foreach (var pair in layout.Parts)
            {
                var sprite = FindSprite(pair.Value);
                if (sprite == null)
                {
                    continue;
                }

                var part = _pool.Get();
                part.sprite = sprite;
                part.transform.localPosition = CellCenter(pair.Key);
                _active.Add(part);
            }
        }

        private Vector3 CellCenter(PartCell cell) =>
            new Vector3((cell.X + 0.5f) * _cellSize, (cell.Y + 0.5f) * _cellSize, 0);

        private Sprite FindSprite(string id)
        {
            foreach (var art in _arts)
            {
                if (art.Id == id)
                {
                    return art.Sprite;
                }
            }

            return null;
        }
    }
}
