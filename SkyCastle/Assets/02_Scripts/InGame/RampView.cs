using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;
using UnityEngine.Pool;

namespace SkyCastle.InGame
{
    /// <summary>슬라이드 끝에서 이어 붙인 점프대 조각들을 한 줄로 이어 그리고, 펭귄이 지나갈 점들을 알려 준다.</summary>
    public sealed class RampView : MonoBehaviour
    {
        [SerializeField] private SlideView _slide;
        [SerializeField] private RampRibbon _ribbon;
        [Tooltip("다음에 붙을 조각을 미리 보여 주는 반투명 띠")]
        [SerializeField] private RampRibbon _preview;
        [SerializeField] private RampShape _shape = new RampShape();
        [Tooltip("끊어진 다리 그림")]
        [SerializeField] private RampDecorView _decorPrefab;
        [SerializeField] private RampDecor[] _decors;
        [SerializeField] private RampPillars _pillars;
        [SerializeField] private Camera _camera;
        [Tooltip("이미 붙인 조각에 이 거리(유닛) 안으로 끌어오면 그 조각을 바꾼다. 아니면 끝에 붙인다")]
        [SerializeField] private float _reach = 1.1f;
        [SerializeField] private Color _previewColor = new Color(1, 1, 1, 0.5f);

        private RampCurve _curve;
        private RampCurve _previewCurve;
        private readonly List<RampStep> _steps = new List<RampStep>();
        private readonly List<RampDecorView> _placed = new List<RampDecorView>();
        private readonly List<RampDecorView> _previewed = new List<RampDecorView>();
        private ObjectPool<RampDecorView> _pool;

        private void Awake()
        {
            _curve = new RampCurve(_shape);
            _previewCurve = new RampCurve(_shape);
            _pool = new ObjectPool<RampDecorView>(
                () => Instantiate(_decorPrefab, transform),
                view => view.gameObject.SetActive(true),
                view => view.gameObject.SetActive(false));
        }

        /// <summary>점프대 길의 점 개수. 조각이 없으면 0이다.</summary>
        public int Count => _curve.Points.Count;

        /// <summary>점프대 길의 index번째 점. 슬라이드가 움직이면 같이 움직인다.</summary>
        public Vector3 Point(int index) => transform.TransformPoint(_curve.Points[index]);

        /// <summary>piece번째 조각을 다 지난 점의 번호.</summary>
        public int PieceEnd(int piece) => _curve.Ends[piece];

        public int PieceCount => _curve.Middles.Count;

        /// <summary>piece번째 조각 가운데쯤 되는 점의 번호. 파츠를 붙이는 자리다. 자리가 없는 조각(경사가 아닌 것)은 -1.</summary>
        public int PieceMiddle(int piece) => _curve.Middles[piece];

        /// <summary>특별한 조각의 구간들. 지나는 순서다.</summary>
        public IReadOnlyList<RampSpan> Spans => _curve.Spans;

        /// <summary>index번째 점이 루프를 도는 중인가.</summary>
        public bool IsLoop(int index) => _curve.IsLoop(index);

        /// <summary>루프를 도는 중인 index번째 점까지 앞 점보다 실제로 내려간 높이(회오리).</summary>
        public float SinkAt(int index) => _curve.SinkAt(index);

        /// <summary>화면 좌표가 가리키는 조각의 번호. 붙인 조각이 가까이 없으면 조각 수(끝에 새로 붙일 자리)를 돌려준다.</summary>
        public int PieceAt(Vector2 screenPoint)
        {
            Vector2 local = transform.InverseTransformPoint(_camera.ScreenToWorldPoint(screenPoint));
            var joints = _curve.Joints;
            var count = _curve.Middles.Count;
            if (count == 0)
            {
                return 0;
            }

            var tip = joints[count];
            var piece = count;
            var best = Mathf.Min(_reach, DistanceTo(local, tip, tip + (tip - joints[count - 1]))); // 끝 너머에 더 가까우면 새로 붙인다
            for (var i = 0; i < count; i++)
            {
                var distance = DistanceTo(local, joints[i], joints[i + 1]);
                if (distance < best)
                {
                    best = distance;
                    piece = i;
                }
            }

            return piece;
        }

        /// <summary>점에서 선분까지의 거리.</summary>
        private static float DistanceTo(Vector2 point, Vector2 from, Vector2 to)
        {
            var line = to - from;
            var along = Mathf.Clamp01(Vector2.Dot(point - from, line) / Mathf.Max(1e-6f, line.sqrMagnitude));
            return Vector2.Distance(point, from + line * along);
        }

        public void Draw(IReadOnlyList<RampStep> steps)
        {
            _steps.Clear();
            _steps.AddRange(steps);
            _curve.Floor = Floor();
            _curve.Build(EndLocal(), EndDirection(), _steps);
            _ribbon.Draw(_curve, 0, EndDirection());
            _pillars.Draw(_curve, _curve.Floor);
            Clear(_placed);
            foreach (var span in _curve.Spans)
            {
                Decorate(_curve, span, Color.white, _placed);
            }
        }

        /// <summary>at번째 조각이 바뀐 모습(steps)을 그 조각부터 끝까지 흐리게 보여 준다. 뒤에 이은 조각들도 함께 옮겨 간다.</summary>
        public void ShowPreview(IReadOnlyList<RampStep> steps, int at)
        {
            _previewCurve.Floor = Floor();
            _previewCurve.Build(EndLocal(), EndDirection(), steps);
            _preview.gameObject.SetActive(true);
            _preview.Draw(_previewCurve, _previewCurve.Starts[at], EndDirection());
            Clear(_previewed);
            foreach (var span in _previewCurve.Spans)
            {
                if (span.Start >= _previewCurve.Starts[at])
                {
                    Decorate(_previewCurve, span, _previewColor, _previewed);
                }
            }
        }

        public void HidePreview()
        {
            _preview.gameObject.SetActive(false);
            Clear(_previewed);
        }

        private void Clear(List<RampDecorView> views)
        {
            foreach (var view in views)
            {
                _pool.Release(view);
            }

            views.Clear();
        }

        private void Decorate(RampCurve curve, RampSpan span, Color color, List<RampDecorView> views)
        {
            foreach (var decor in _decors)
            {
                if (decor.Kind != span.Kind)
                {
                    continue;
                }

                var from = curve.Points[span.Start];
                var to = curve.Points[span.End];
                if (decor.OnEdges)
                {
                    Add(decor, from, 0, false, color, views);
                    Add(decor, to, 0, true, color, views);
                    return;
                }

                var direction = to - from;
                Add(decor, (from + to) / 2, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, false, color, views);
                return;
            }
        }

        private void Add(RampDecor decor, Vector2 position, float angle, bool flip, Color color, List<RampDecorView> views)
        {
            var view = _pool.Get();
            view.Place(decor, position, angle, flip, color);
            views.Add(view);
        }

        /// <summary>길이 내려갈 수 있는 가장 낮은 높이. 슬라이드의 가장 낮은 곳과 같다.</summary>
        private float Floor()
        {
            var lowest = float.MaxValue;
            for (var i = 0; i < _slide.PointCount; i++)
            {
                lowest = Mathf.Min(lowest, Local(i).y);
            }

            return lowest + _shape.FloorMargin;
        }

        private Vector2 EndLocal() => Local(_slide.PointCount - 1);

        /// <summary>슬라이드가 끝나는 방향. 마지막 점들은 겹쳐 있을 수 있어 떨어진 점을 찾는다.</summary>
        private Vector2 EndDirection()
        {
            var end = EndLocal();
            for (var i = _slide.PointCount - 2; i >= 0; i--)
            {
                var offset = end - Local(i);
                if (offset.sqrMagnitude > 0.01f)
                {
                    return offset.normalized;
                }
            }

            return Vector2.right;
        }

        private Vector2 Local(int index) => transform.InverseTransformPoint(_slide.Point(index));
    }
}
