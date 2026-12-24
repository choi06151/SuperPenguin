using System.Collections.Generic;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 곡선을 따라 휘어지는 얼음 띠. 가로로 이어지는 그림을 메시에 입힌다.
    /// 슬라이드 그림처럼 두께를 세로로 재서(법선 방향이 아님) 슬라이드와 단면이 맞고, 급하게 꺾여도 안쪽이 접히지 않는다. 가파른 곳은 곡선이 정해 주는 방향으로 눕혀 재서 얇아 보이지 않게 한다. 두께가 일정해야 그림이 찌그러지지 않는다.
    /// 360도 루프에서만 곡선이 정해 주는 방향(원의 안쪽)으로 두께를 잰다.
    /// </summary>
    public sealed class RampRibbon : MonoBehaviour
    {
        [Tooltip("뒤쪽(테두리·얼음 길)과 앞쪽(앞면·고드름). 같은 메시를 쓰고 그림만 다르다")]
        [SerializeField] private MeshRenderer _back;
        [SerializeField] private MeshRenderer _front;
        [Tooltip("띠가 끝나는 곳의 마감선")]
        [SerializeField] private SpriteRenderer _cap;
        [SerializeField] private int _backOrder = 2;
        [SerializeField] private int _frontOrder = 11;
        [SerializeField] private Color _color = Color.white;
        [Tooltip("그림 한 장의 크기(유닛)")]
        [SerializeField] private Vector2 _tile = new Vector2(5.12f, 2.56f);
        [Tooltip("그림 위 끝에서 펭귄이 지나는 선까지의 거리(유닛)")]
        [SerializeField] private float _lineFromTop = 0.9f;
        [Tooltip("슬라이드 끝의 마감선을 덮으려고 뒤로 겹치는 길이(유닛)")]
        [SerializeField] private float _overlap = 0.14f;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private Mesh _mesh;

        private void Awake()
        {
            _mesh = new Mesh { name = "Ramp" };
            _mesh.MarkDynamic();
            _back.GetComponent<MeshFilter>().sharedMesh = _mesh;
            _front.GetComponent<MeshFilter>().sharedMesh = _mesh;
            _back.sortingOrder = _backOrder;
            _front.sortingOrder = _frontOrder;
            _cap.sortingOrder = _frontOrder + 1;
            _cap.color = _color;
        }

        private void OnDestroy() => Destroy(_mesh);

        /// <summary>curve의 first번째 점부터 끝까지 그린다. 점이 없으면 지운다.</summary>
        public void Draw(RampCurve curve, int first, Vector2 startDirection)
        {
            var points = curve.Points;
            _mesh.Clear();
            var visible = points.Count - first >= 2;
            _cap.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            _vertices.Clear();
            _uvs.Clear();
            _colors.Clear();
            _triangles.Clear();
            var along = -_overlap;
            if (first == 0)
            {
                AddColumn(points[0] - startDirection * _overlap, Vector2.up, along);
            }

            along = 0;
            for (var i = 1; i <= first; i++)
            {
                along += Vector2.Distance(points[i - 1], points[i]); // 미리보기도 본 띠와 무늬가 이어지게
            }

            for (var i = first; i < points.Count; i++)
            {
                if (i > first)
                {
                    along += Vector2.Distance(points[i - 1], points[i]);
                }

                AddColumn(points[i], curve.Ups[i], along);
            }

            var extra = first == 0 ? 1 : 0; // 맨 앞에 겹치려고 넣은 칸
            for (var i = 0; i < _vertices.Count - 2; i += 2)
            {
                if (curve.IsBroken(first + i / 2 - extra))
                {
                    continue;
                }

                _triangles.Add(i);
                _triangles.Add(i + 2);
                _triangles.Add(i + 1);
                _triangles.Add(i + 1);
                _triangles.Add(i + 2);
                _triangles.Add(i + 3);
            }

            _mesh.SetVertices(_vertices);
            _mesh.SetUVs(0, _uvs);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateBounds();

            var end = points[points.Count - 1];
            var up = curve.Ups[points.Count - 1];
            _cap.transform.localPosition = new Vector3(end.x, end.y, 0);
            _cap.transform.localRotation = Quaternion.FromToRotation(Vector3.up, up);
            _cap.transform.localScale = new Vector3(1, up.magnitude, 1);
        }

        private void AddColumn(Vector2 point, Vector2 up, float along)
        {
            _vertices.Add(point + up * _lineFromTop);
            _vertices.Add(point + up * (_lineFromTop - _tile.y));
            _uvs.Add(new Vector2(along / _tile.x, 1));
            _uvs.Add(new Vector2(along / _tile.x, 0));
            _colors.Add(_color);
            _colors.Add(_color);
        }
    }
}
