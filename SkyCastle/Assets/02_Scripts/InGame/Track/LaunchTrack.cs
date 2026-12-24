using System;
using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 펀치에 맞은 자리부터 점프대 끝까지 이어진 길. 길의 점과 그 위의 파츠를 늘어놓고, 그 길을 타는 속력은 LaunchRun이 구한다.
    /// 좌표는 모두 카메라가 제자리일 때의 것이다.
    /// </summary>
    public sealed class LaunchTrack : MonoBehaviour
    {
        [SerializeField] private SlideView _slide;
        [SerializeField] private RampView _ramp;
        [SerializeField] private BuildBoard _board;
        [SerializeField] private StageScroll _scroll;
        [Tooltip("펭귄이 펀치를 맞는 자리(슬라이드 맨 왼쪽 기준 화면 x)")]
        [SerializeField] private float _startX = -3.1f;
        [Tooltip("파츠가 붙은 자리의 경사를 잴 때 앞뒤로 보는 길이(유닛)")]
        [SerializeField] private float _slopeSpan = 0.5f;
        [Tooltip("발사 각도를 재는 길 끝부분의 길이(유닛)")]
        [SerializeField] private float _exitSpan = 0.6f;
        [Tooltip("길을 타는 속력")]
        [SerializeField] private LaunchRun _run = new LaunchRun();

        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<PartPass> _passes = new List<PartPass>();
        private IReadOnlyList<RampStep> _steps;
        private int _start;

        public IReadOnlyList<Vector3> Points => _points;

        /// <summary>지나갈 파츠들. 만나는 순서다.</summary>
        public IReadOnlyList<PartPass> Passes => _passes;

        /// <summary>점프대의 특별한 구간들. 지나는 순서다.</summary>
        public IReadOnlyList<RampSpan> Spans => _ramp.Spans;

        /// <summary>이번에 Build한 길을 타는 속력과 그동안 얻는 것.</summary>
        public LaunchRun Run => _run;

        /// <summary>슬라이드가 끝나는 점의 번호. 그다음부터 점프대다.</summary>
        public int SlideEnd { get; private set; }

        /// <summary>슬라이드의 맨 처음. 펀치 기계를 놓는 자리다.</summary>
        public Vector3 Deck => _slide.Point(0);

        /// <summary>펀치를 맞고 미끄러지기 시작하는 자리.</summary>
        public Vector3 StartPoint => _slide.Point(_start);

        public Vector3 End => _points[_points.Count - 1];

        /// <summary>길을 타는 동안 앞으로 간 거리(m). 기록에 더한다.</summary>
        public double Meters => End.x - _points[0].x;

        /// <summary>길을 떠나는 방향(도).</summary>
        public float ExitAngle => AngleAt(_points.Count - 1);

        /// <summary>점프대에서의 점 번호. 슬라이드 위면 음수다.</summary>
        public int RampPoint(int index) => index - SlideEnd - 1;

        /// <summary>슬라이드와 점프대를 그린다.</summary>
        public void Draw(IUpgradeLevels levels, IReadOnlyList<RampStep> steps)
        {
            _slide.Show(levels.UpgradeLevel("length"));
            Draw(steps);
        }

        /// <summary>점프대만 다시 그린다.</summary>
        public void Draw(IReadOnlyList<RampStep> steps)
        {
            _steps = steps;
            _ramp.Draw(steps);
        }

        /// <summary>지금 슬라이드에서 펀치를 맞을 자리를 찾는다.</summary>
        public void FindStart()
        {
            _start = 1;
            while (_start < _slide.PointCount - 2 && _slide.Point(_start).x < _startX)
            {
                _start++;
            }
        }

        /// <summary>그려 둔 모양대로 길을 잇고 속력을 구한다. 카메라가 제자리일 때 부른다.</summary>
        public void Build(IStageStats stats)
        {
            _points.Clear();
            for (var i = _start; i < _slide.PointCount; i++)
            {
                _points.Add(_slide.Point(i));
            }

            SlideEnd = _points.Count - 1;
            for (var i = 0; i < _ramp.Count; i++)
            {
                _points.Add(_ramp.Point(i));
            }

            FindPasses(stats);
            _run.Build(this, _ramp, _steps, stats);
        }

        /// <summary>길 끝의 속력·각도·높이로 비행을 시작한다.</summary>
        public Flight CreateFlight(IStageStats stats) =>
            _run.CreateFlight(ExitAngle, Math.Max(0, End.y - _scroll.GroundY), stats);

        /// <summary>index번째 점에서 떨어졌다. 그 뒤의 길과 파츠는 지나가지 않는다.</summary>
        public void CutAfter(int index)
        {
            _points.RemoveRange(index + 1, _points.Count - index - 1);
            _passes.RemoveAll(pass => pass.Index > index);
        }

        /// <summary>길의 index에서 나아가는 방향(도). 손그림 선은 점 하나하나가 떨려서, 뒤로 _exitSpan만큼 떨어진 점부터의 방향으로 잰다.</summary>
        private float AngleAt(int index)
        {
            var from = index;
            while (from > 0 && (_points[index] - _points[from]).sqrMagnitude < _exitSpan * _exitSpan)
            {
                from--;
            }

            var direction = _points[index] - _points[from];
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        /// <summary>붙인 파츠를 펭귄이 만나는 순서대로 늘어놓는다.</summary>
        private void FindPasses(IPartStats stats)
        {
            _passes.Clear();
            foreach (var part in _board.Parts)
            {
                var index = NearestTo(part.transform.position);
                var kind = stats.PartKindOf(part.Id);
                _passes.Add(new PartPass(part, kind, stats.PartEffect(part.Slot) * SlopeFit(kind, index), index));
            }

            _passes.Sort((a, b) => a.Index.CompareTo(b.Index));
        }

        /// <summary>루프가 있으면 x가 앞뒤로 오가므로 가장 가까운 점을 찾는다.</summary>
        private int NearestTo(Vector3 position)
        {
            var nearest = 0;
            for (var i = 1; i < _points.Count; i++)
            {
                if ((_points[i] - position).sqrMagnitude < (_points[nearest] - position).sqrMagnitude)
                {
                    nearest = i;
                }
            }

            return nearest;
        }

        /// <summary>그 자리의 경사가 파츠에 얼마나 맞는가(0~1). 얼음 터널은 내리막, 대포는 오르막이 가파를수록 세다.</summary>
        private double SlopeFit(PartKind kind, int index)
        {
            switch (kind)
            {
                case PartKind.Tunnel:
                    return Math.Max(0, -Steepness(index));
                case PartKind.Cannon:
                    return Math.Max(0, Steepness(index));
                default:
                    return 1;
            }
        }

        /// <summary>길의 index번째 점이 얼마나 가파른가(-1~1). 올라가면 +.</summary>
        private float Steepness(int index)
        {
            var from = index;
            var to = index;
            while (from > 0 && (_points[index] - _points[from]).sqrMagnitude < _slopeSpan * _slopeSpan)
            {
                from--;
            }

            while (to < _points.Count - 1 && (_points[index] - _points[to]).sqrMagnitude < _slopeSpan * _slopeSpan)
            {
                to++;
            }

            return (_points[to] - _points[from]).normalized.y;
        }
    }
}
