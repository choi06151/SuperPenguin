using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace SkyCastle.InGame
{
    /// <summary>슬라이드 끝에서 이어 붙인 점프대 조각들을 그리고, 펭귄이 지나갈 점들을 알려 준다.</summary>
    public sealed class RampView : MonoBehaviour
    {
        [SerializeField] private SlideView _slide;
        [SerializeField] private SpriteRenderer _piecePrefab;
        [Tooltip("다음에 붙을 조각을 미리 보여 주는 반투명 그림")]
        [SerializeField] private SpriteRenderer _preview;
        [Tooltip("조각 하나의 길이(유닛)")]
        [SerializeField] private float _pieceLength = 0.9f;
        [SerializeField] private Color _previewColor = new Color(1f, 1f, 1f, 0.55f);

        private readonly List<SpriteRenderer> _active = new List<SpriteRenderer>();
        private readonly List<Vector2> _local = new List<Vector2>();
        private ObjectPool<SpriteRenderer> _pool;

        /// <summary>슬라이드 끝 다음부터의 점 개수 (조각 개수와 같다).</summary>
        public int Count => _local.Count;

        public float PieceLength => _pieceLength;

        private void Awake()
        {
            _pool = new ObjectPool<SpriteRenderer>(
                () => Instantiate(_piecePrefab, transform),
                piece => piece.gameObject.SetActive(true),
                piece => piece.gameObject.SetActive(false));
            HidePreview();
        }

        /// <summary>i번째 조각이 끝나는 점. 슬라이드가 움직이면 같이 움직인다.</summary>
        public Vector3 Point(int index) => transform.TransformPoint(_local[index]);

        public void Draw(IReadOnlyList<float> angles)
        {
            foreach (var piece in _active)
            {
                _pool.Release(piece);
            }

            _active.Clear();
            _local.Clear();
            var cursor = EndLocal();
            foreach (var angle in angles)
            {
                var piece = _pool.Get();
                Place(piece, cursor, angle);
                _active.Add(piece);
                cursor += Direction(angle) * _pieceLength;
                _local.Add(cursor);
            }
        }

        /// <summary>끌고 있는 조각이 붙을 자리를 끝에 흐리게 보여 준다.</summary>
        public void ShowPreview(float angle)
        {
            var end = _local.Count > 0 ? _local[_local.Count - 1] : EndLocal();
            _preview.gameObject.SetActive(true);
            _preview.color = _previewColor;
            Place(_preview, end, angle);
        }

        public void HidePreview() => _preview.gameObject.SetActive(false);

        private Vector2 EndLocal() =>
            transform.InverseTransformPoint(_slide.Point(_slide.PointCount - 1));

        private static Vector2 Direction(float angle) =>
            new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

        /// <summary>그림 한 장을 시작점에서 angle 방향으로 길이만큼 눕힌다. 그림 가운데가 구간 가운데에 온다.</summary>
        private void Place(SpriteRenderer piece, Vector2 from, float angle)
        {
            var middle = from + Direction(angle) * (_pieceLength * 0.5f);
            piece.transform.localPosition = new Vector3(middle.x, middle.y, 0);
            piece.transform.localRotation = Quaternion.Euler(0, 0, angle);
            var width = piece.sprite.bounds.size.x;
            piece.transform.localScale = new Vector3(_pieceLength * 1.04f / width, 1, 1); // 살짝 겹쳐서 틈이 안 보이게
        }
    }
}
