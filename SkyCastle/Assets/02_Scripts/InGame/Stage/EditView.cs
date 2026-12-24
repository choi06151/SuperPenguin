using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>발사를 기다리는 동안 화면을 어디에 둘지 정한다: 출발대, 좌우로 둘러보기, 만들고 있는 점프대.</summary>
    public sealed class EditView : MonoBehaviour
    {
        [SerializeField] private SlideView _slide;
        [SerializeField] private RampView _ramp;
        [SerializeField] private StageScroll _scroll;
        [SerializeField] private StageEffects _effects;
        [Tooltip("점프대 모양을 만들 때 화면이 오른쪽으로 옮겨 가는 거리. 슬라이드 끝과 점프대가 보이게 한다")]
        [SerializeField] private float _editShift = 3.5f;
        [Tooltip("화살표 버튼을 한 번 누를 때 화면이 옮겨 가는 거리")]
        [SerializeField] private float _panStep = 3f;
        [Tooltip("점프대 끝에서 화면 오른쪽 끝까지 비워 두는 거리. 다음 조각을 놓을 자리다")]
        [SerializeField] private float _editMargin = 2.5f;

        private Vector2 _spot;

        /// <summary>점프대를 만드는 중이거나 그만큼 물러나서 보고 있다.</summary>
        public bool IsEditing { get; private set; }

        /// <summary>화면이 출발대에 있다.</summary>
        public bool IsHome => !IsEditing && _spot.x <= 0.01f;

        /// <summary>화면이 오른쪽으로 옮겨 가 있다.</summary>
        public bool IsPanned => _spot.x > 0;

        /// <summary>출발대로 돌아간다. 화면은 Apply를 불러야 움직인다.</summary>
        public void GoHome()
        {
            IsEditing = false;
            _spot = Vector2.zero;
        }

        /// <summary>만드는 모드를 켜고 끈다. 끄면 출발대로 돌아간다. 화면은 Apply를 불러야 움직인다.</summary>
        public void SetEditing(bool editing)
        {
            if (IsEditing && !editing)
            {
                _spot = Vector2.zero;
            }

            IsEditing = editing;
        }

        /// <summary>한 걸음 옮긴다. direction은 -1(왼쪽) 또는 1(오른쪽). backOff면 출발대를 벗어나는 동안 만들 때처럼 물러나서 본다.</summary>
        public void Pan(int direction, bool backOff)
        {
            _spot.x = Mathf.Clamp(_spot.x + direction * _panStep, 0, Mathf.Max(_editShift, RampEnd().x - _editMargin));
            IsEditing = backOff ? IsPanned : IsEditing;
        }

        public void Apply() => _scroll.MoveTo(_spot);

        /// <summary>지금 자리에서 점프대가 보이게 물러난다.</summary>
        public void LookAround() => LookAt(_spot.x, _spot.x, SurveyRamp());

        /// <summary>슬라이드 끝부터 점프대 전체가 보이게 물러난다. 너무 길면 끝 조각이 오른쪽에 오게 옮긴다.</summary>
        public void FocusRampEnd()
        {
            var view = SurveyRamp();
            var from = _slide.Point(_slide.PointCount - 1).x + _scroll.Offset.x;
            var to = RampEnd().x + _editMargin;
            LookAt(Mathf.Max(_editShift, to - from > view.width ? to - view.width / 2 : (from + to) / 2), to, view);
        }

        /// <summary>카메라가 제자리(0,0)일 때의 점프대 맨 끝 좌표. 조각이 없으면 슬라이드 끝.</summary>
        private Vector3 RampEnd()
        {
            var end = _ramp.Count > 0 ? _ramp.Point(_ramp.Count - 1) : _slide.Point(_slide.PointCount - 1);
            return end + new Vector3(_scroll.Offset.x, _scroll.Offset.y, 0);
        }

        /// <summary>x가 화면 가운데에 오게 옮긴다. 그 화면에 보이는 점프대가 너무 높으면 위로 따라 올라가되, focus에 가장 가까운 점은 늘 보인다.</summary>
        private void LookAt(float x, float focus, Rect view)
        {
            var highest = 0f;
            var focused = 0f;
            var nearest = float.MaxValue;
            for (var i = 0; i < _ramp.Count; i++)
            {
                var point = _ramp.Point(i) + (Vector3)_scroll.Offset;
                highest = Mathf.Abs(point.x - x) < view.width / 2 ? Mathf.Max(highest, point.y) : highest;
                if (Mathf.Abs(point.x - focus) < nearest)
                {
                    nearest = Mathf.Abs(point.x - focus);
                    focused = point.y;
                }
            }

            _spot = new Vector2(x, Mathf.Max(0, Mathf.Min(highest - view.yMax, focused - view.yMin)));
            Apply();
        }

        private Rect SurveyRamp()
        {
            var from = _slide.Point(_slide.PointCount - 1);
            var box = new Rect(from.x, _scroll.GroundY, RampEnd().x - _scroll.Offset.x + _editMargin - from.x, 0);
            for (var i = 0; i < _ramp.Count; i++)
            {
                box.yMax = Mathf.Max(box.yMax, _ramp.Point(i).y + _scroll.Offset.y);
            }

            return _effects.Survey(box);
        }
    }
}
