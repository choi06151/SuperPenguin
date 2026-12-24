using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>카메라가 움직인 것처럼 슬라이드·땅·바다를 반대로 민다. 무대의 기준이 되는 높이와 자리도 여기서 정한다.</summary>
    public sealed class StageScroll : MonoBehaviour
    {
        [SerializeField] private Transform _slideRoot;
        [SerializeField] private Transform _groundRoot;
        [Tooltip("땅 뒤에 깔린 가로로 이어지는 바다. 땅이 지나간 자리를 채운다")]
        [SerializeField] private Transform _water;
        [Tooltip("바다 그림 한 장의 가로 길이(유닛)")]
        [SerializeField] private float _waterTile = 12f;
        [SerializeField] private RegionGround _ground;
        [SerializeField] private StageEffects _effects;
        [Tooltip("땅의 높이(카메라가 제자리일 때의 화면 y)")]
        [SerializeField] private float _groundY = -2.9f;
        [Tooltip("비행 중 펭귄이 머무는 화면 위치")]
        [SerializeField] private Vector2 _flightSpot = new Vector2(0, 2);

        /// <summary>카메라가 제자리에서 움직인 만큼(유닛).</summary>
        public Vector2 Offset { get; private set; }

        public float GroundY => _groundY;

        public Vector2 FlightSpot => _flightSpot;

        public void MoveTo(Vector2 offset)
        {
            Offset = offset;
            _slideRoot.localPosition = new Vector3(-offset.x, -offset.y, 0);
            _groundRoot.localPosition = new Vector3(-offset.x, -offset.y, 0);
            SetWater(offset.x);
            _ground.Follow(offset.x);
            _effects.SetScroll(offset.x);
        }

        /// <summary>땅이 카메라 이동만큼 뒤로 흐르는 동안 바다 무늬도 같이 흐르며 끊기지 않게 이어진다.</summary>
        private void SetWater(float cameraX)
        {
            var local = _water.localPosition;
            local.x = cameraX + Mathf.Repeat(-cameraX, _waterTile) - _waterTile;
            _water.localPosition = local;
        }
    }
}
