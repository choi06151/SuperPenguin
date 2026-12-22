using System.Collections.Generic;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>슬라이드 끝에서 이어 붙인 점프대 조각들을 한 줄로 이어 그리고, 펭귄이 지나갈 점들을 알려 준다.</summary>
    public sealed class RampView : MonoBehaviour
    {
        [SerializeField] private SlideView _slide;
        [SerializeField] private RampRibbon _ribbon;
        [Tooltip("다음에 붙을 조각을 미리 보여 주는 반투명 띠")]
        [SerializeField] private RampRibbon _preview;
        [Tooltip("조각 하나의 길이(유닛)")]
        [SerializeField] private float _pieceLength = 0.9f;

        [Tooltip("360도 루프의 반지름(유닛). 클수록 돌 때 더 빨라야 한다")]
        [SerializeField] private float _loopRadius = 1.5f;
        [Tooltip("루프를 도는 동안 앞으로 나가는 거리(유닛)")]
        [SerializeField] private float _loopDrift = 1.4f;

        private RampCurve _curve;
        private RampCurve _previewCurve;
        private readonly List<float> _angles = new List<float>();

        private void Awake()
        {
            _curve = new RampCurve(_loopRadius, _loopDrift);
            _previewCurve = new RampCurve(_loopRadius, _loopDrift);
        }

        /// <summary>점프대 길의 점 개수. 조각이 없으면 0이다.</summary>
        public int Count => _curve.Points.Count;

        /// <summary>점프대 길의 index번째 점. 슬라이드가 움직이면 같이 움직인다.</summary>
        public Vector3 Point(int index) => transform.TransformPoint(_curve.Points[index]);

        /// <summary>piece번째 조각을 다 지난 점의 번호.</summary>
        public int PieceEnd(int piece) => _curve.Ends[piece];

        public int PieceCount => _curve.Middles.Count;

        /// <summary>piece번째 조각 가운데쯤 되는 점의 번호. 파츠를 붙이는 자리다. 자리가 없는 조각(루프)은 -1.</summary>
        public int PieceMiddle(int piece) => _curve.Middles[piece];

        public IReadOnlyList<RampLoop> Loops => _curve.Loops;

        public void Draw(IReadOnlyList<RampStep> steps)
        {
            _angles.Clear();
            foreach (var step in steps)
            {
                _angles.Add(step.Angle);
            }

            _curve.Build(EndLocal(), EndDirection(), _angles, _pieceLength);
            _ribbon.Draw(_curve, 0, EndDirection());
        }

        /// <summary>끌고 있는 조각이 붙을 모습을 끝에 흐리게 보여 준다.</summary>
        public void ShowPreview(float angle)
        {
            _angles.Add(angle);
            _previewCurve.Build(EndLocal(), EndDirection(), _angles, _pieceLength);
            _angles.RemoveAt(_angles.Count - 1);
            _preview.gameObject.SetActive(true);
            _preview.Draw(_previewCurve, _previewCurve.LastPieceStart, EndDirection());
        }

        public void HidePreview() => _preview.gameObject.SetActive(false);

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
