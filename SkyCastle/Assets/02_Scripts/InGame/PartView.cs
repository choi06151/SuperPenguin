using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>트랙에 붙은 파츠 하나. 그림을 길의 경사와 굽이에 맞춰 휘어서 얼음에 물린 것처럼 보이게 한다.</summary>
    public sealed class PartView : MonoBehaviour
    {
        private const int Columns = 12;

        private static readonly int MainTexture = Shader.PropertyToID("_MainTex");

        [SerializeField] private MeshRenderer _back;
        [SerializeField] private MeshRenderer _front;
        [SerializeField] private PopEffect _pop;
        [Tooltip("점프대 띠(2)보다 앞, 펭귄(5)보다 뒤")]
        [SerializeField] private int _backOrder = 3;
        [Tooltip("점프대 앞면(11)보다 앞")]
        [SerializeField] private int _frontOrder = 13;
        [Tooltip("펭귄이 지나갈 때 늘어났다 줄어드는 세기. 스프링은 더 크다")]
        [SerializeField] private float _hitStrength = 0.35f;
        [SerializeField] private float _springStrength = 0.8f;
        [Tooltip("그림 크기(유닛). 그림 세로 가운데가 펭귄이 지나는 선이다")]
        [SerializeField] private Vector2 _size = new Vector2(1f, 3f);

        private readonly Vector3[] _vertices = new Vector3[(Columns + 1) * 2];
        private readonly Color[] _colors = new Color[(Columns + 1) * 2];
        private Mesh _mesh;
        private MaterialPropertyBlock _block;

        public string Id { get; private set; }
        public PartSlot Slot { get; set; }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _mesh = CreateMesh();
            _back.GetComponent<MeshFilter>().sharedMesh = _mesh;
            _front.GetComponent<MeshFilter>().sharedMesh = _mesh;
            _back.sortingOrder = _backOrder;
            _front.sortingOrder = _frontOrder;
        }

        private void OnDestroy() => Destroy(_mesh);

        /// <summary>track을 따라 distance만큼 간 곳에 붙인다.</summary>
        public void Attach(PartArt art, TrackLine track, float distance, Color color)
        {
            Id = art.Id;
            var center = track.At(distance);
            transform.localPosition = center;
            for (var i = 0; i <= Columns; i++)
            {
                var offset = track.At(distance + ((float)i / Columns - 0.5f) * _size.x) - center;
                _vertices[i * 2] = new Vector3(offset.x, offset.y + _size.y / 2, 0);
                _vertices[i * 2 + 1] = new Vector3(offset.x, offset.y - _size.y / 2, 0);
                _colors[i * 2] = color;
                _colors[i * 2 + 1] = color;
            }

            _mesh.vertices = _vertices;
            _mesh.colors = _colors;
            _mesh.RecalculateBounds();
            SetTexture(_back, art.Back);
            SetTexture(_front, art.Front);
        }

        /// <summary>방금 붙인 파츠가 철컥 물리는 느낌으로 튄다.</summary>
        public void Pop() => _pop.Play();

        /// <summary>펭귄이 지나가며 파츠를 작동시켰다.</summary>
        public void Trigger(PartKind kind) =>
            _pop.Play(kind == PartKind.Spring ? _springStrength : _hitStrength);

        private void SetTexture(Renderer target, Texture texture)
        {
            _block.SetTexture(MainTexture, texture);
            target.SetPropertyBlock(_block);
        }

        private Mesh CreateMesh()
        {
            var mesh = new Mesh { name = "Part" };
            var uvs = new Vector2[_vertices.Length];
            var triangles = new int[Columns * 6];
            for (var i = 0; i <= Columns; i++)
            {
                uvs[i * 2] = new Vector2((float)i / Columns, 1);
                uvs[i * 2 + 1] = new Vector2((float)i / Columns, 0);
            }

            for (var i = 0; i < Columns; i++)
            {
                var v = i * 2;
                var t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            mesh.vertices = _vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            return mesh;
        }
    }
}
