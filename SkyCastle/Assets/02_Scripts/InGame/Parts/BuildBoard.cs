using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;
using UnityEngine.Pool;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 트랙(슬라이드 + 점프대)의 파츠 장착 자리. 화면 좌표에서 가장 가까운 자리를 찾고, 붙인 파츠를 길에 맞춰 그린다.
    /// 슬라이드 자리는 개수가 정해져 있고, 점프대는 조각마다 자리가 하나씩 있다.
    /// </summary>
    public sealed class BuildBoard : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [Tooltip("파츠가 놓이는 부모. 슬라이드 아래에 둬서 비행 중 함께 지나간다")]
        [SerializeField] private Transform _root;
        [SerializeField] private SlideView _slide;
        [SerializeField] private RampView _ramp;
        [SerializeField] private PartView _partPrefab;
        [SerializeField] private SpriteRenderer _slotPrefab;
        [Tooltip("끌고 있는 파츠가 붙을 모습을 보여 주는 반투명 파츠")]
        [SerializeField] private PartView _preview;
        [SerializeField] private PartArt[] _arts;
        [Tooltip("슬라이드 위 장착 자리 개수")]
        [SerializeField] private int _slideSlots = 8;
        [Tooltip("이 x(슬라이드 기준)보다 왼쪽은 펀치 기계와 펭귄 자리라 비워 둔다")]
        [SerializeField] private float _startX = -2.4f;
        [Tooltip("손가락에서 이 거리(유닛) 안에 있는 자리에 붙는다")]
        [SerializeField] private float _reach = 1.3f;
        [SerializeField] private Color _freeColor = new Color(0.75f, 1f, 0.75f, 0.75f);
        [SerializeField] private Color _blockedColor = new Color(1f, 0.4f, 0.35f, 0.6f);

        private readonly TrackLine _track = new TrackLine();
        private readonly Dictionary<PartSlot, float> _slots = new Dictionary<PartSlot, float>();
        private readonly List<PartView> _activeParts = new List<PartView>();
        private readonly List<SpriteRenderer> _activeMarks = new List<SpriteRenderer>();
        private readonly Dictionary<PartSlot, int> _drawn = new Dictionary<PartSlot, int>();
        private ObjectPool<PartView> _parts;
        private ObjectPool<SpriteRenderer> _marks;
        private SlideLayout _layout;
        private bool _building;

        /// <summary>트랙에 붙어 있는 파츠들. 순서는 정해져 있지 않다.</summary>
        public IReadOnlyList<PartView> Parts => _activeParts;

        private void Awake()
        {
            _parts = new ObjectPool<PartView>(
                () => Instantiate(_partPrefab, _root),
                part => part.gameObject.SetActive(true),
                part => part.gameObject.SetActive(false));
            _marks = new ObjectPool<SpriteRenderer>(
                () => Instantiate(_slotPrefab, _root),
                mark => mark.gameObject.SetActive(true),
                mark => mark.gameObject.SetActive(false));
        }

        /// <summary>배치 모드에서만 빈 자리를 표시한다.</summary>
        public void Show(bool building)
        {
            _building = building;
            HidePreview();
            DrawMarks();
        }

        public bool TryGetSlot(Vector2 screenPoint, out PartSlot slot)
        {
            var world = _camera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, Mathf.Abs(_camera.transform.position.z)));
            Vector2 local = _root.InverseTransformPoint(world);
            slot = default;
            var best = _reach;
            foreach (var pair in _slots)
            {
                var distance = Vector2.Distance(local, _track.At(pair.Value));
                if (distance < best)
                {
                    best = distance;
                    slot = pair.Key;
                }
            }

            return best < _reach;
        }

        /// <summary>끌고 있는 파츠가 붙을 모습을 그 자리에 미리 보여 준다. 같은 파츠와 합쳐지면 다음 레벨 모습으로, 못 붙이면 붉게.</summary>
        public void ShowPreview(string id, PartSlot slot, bool placeable)
        {
            var art = FindArt(id);
            if (art == null || !_slots.TryGetValue(slot, out var distance))
            {
                HidePreview();
                return;
            }

            _preview.gameObject.SetActive(true);
            _preview.Attach(art, _track, distance, placeable ? _freeColor : _blockedColor, placeable ? _layout.LevelAt(slot) + 1 : 1);
        }

        public void HidePreview() => _preview.gameObject.SetActive(false);

        /// <summary>붙인 파츠를 그린다. 새로 붙거나 합쳐진 파츠는 한 번 튄다.</summary>
        public void Draw(SlideLayout layout)
        {
            var first = _layout == null;
            _layout = layout;
            BuildSlots();
            foreach (var part in _activeParts)
            {
                _parts.Release(part);
            }

            _activeParts.Clear();
            foreach (var pair in layout.Parts)
            {
                var art = FindArt(pair.Value.Id);
                if (art == null || !_slots.TryGetValue(pair.Key, out var distance))
                {
                    continue;
                }

                var part = _parts.Get();
                part.Attach(art, _track, distance, Color.white, pair.Value.Level);
                part.Slot = pair.Key;
                _activeParts.Add(part);
                if (!first && (!_drawn.TryGetValue(pair.Key, out var level) || level < pair.Value.Level))
                {
                    part.Pop();
                }
            }

            _drawn.Clear();
            foreach (var pair in layout.Parts)
            {
                _drawn[pair.Key] = pair.Value.Level;
            }

            DrawMarks();
        }

        /// <summary>슬라이드나 점프대 모양이 바뀌었다. 파츠를 새 길에 맞춰 다시 붙인다.</summary>
        public void Refresh() => Draw(_layout);

        private void BuildSlots()
        {
            _track.Clear();
            _slots.Clear();
            for (var i = 0; i < _slide.PointCount; i++)
            {
                var point = Local(_slide.Point(i));
                if (point.x >= _startX)
                {
                    _track.Add(point);
                }
            }

            var spacing = _track.Length / _slideSlots;
            for (var i = 0; i < _slideSlots; i++)
            {
                _slots[new PartSlot(false, i)] = (i + 0.5f) * spacing;
            }

            var piece = 0;
            for (var i = 0; i < _ramp.Count; i++)
            {
                _track.Add(Local(_ramp.Point(i)));
                while (piece < _ramp.PieceCount && _ramp.PieceMiddle(piece) < 0)
                {
                    piece++; // 경사가 아닌 조각에는 자리가 없다
                }

                if (piece < _ramp.PieceCount && i == _ramp.PieceMiddle(piece))
                {
                    _slots[new PartSlot(true, piece)] = _track.Length;
                    piece++;
                }
            }
        }

        private void DrawMarks()
        {
            foreach (var mark in _activeMarks)
            {
                _marks.Release(mark);
            }

            _activeMarks.Clear();
            if (!_building || _layout == null)
            {
                return;
            }

            foreach (var pair in _slots)
            {
                if (_layout.Has(pair.Key))
                {
                    continue;
                }

                var mark = _marks.Get();
                mark.transform.localPosition = _track.At(pair.Value);
                _activeMarks.Add(mark);
            }
        }

        private Vector2 Local(Vector3 world) => _root.InverseTransformPoint(world);

        private PartArt FindArt(string id)
        {
            foreach (var art in _arts)
            {
                if (art.Id == id)
                {
                    return art;
                }
            }

            return null;
        }
    }
}
