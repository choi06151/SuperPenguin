using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>제자리에서 둥실거리는 배경 그림(해, 열기구, 구름, 물결). 배치한 자리를 가운데로 오간다.</summary>
    public sealed class Bobber : MonoBehaviour
    {
        [Tooltip("좌우·위아래로 오가는 폭(유닛)")]
        [SerializeField] private Vector2 _sway = new Vector2(0, 0.1f);
        [Tooltip("좌우로 기우는 각도")]
        [SerializeField] private float _tilt;
        [SerializeField] private float _speed = 1.5f;
        [Tooltip("여럿이 한꺼번에 움직이지 않게 어긋내는 값(라디안)")]
        [SerializeField] private float _phase;

        private Vector3 _home;

        private void Awake() => _home = transform.localPosition;

        private void Update()
        {
            var angle = Time.time * _speed + _phase;
            transform.localPosition = _home + new Vector3(_sway.x * Mathf.Cos(angle * 0.5f), _sway.y * Mathf.Sin(angle), 0);
            transform.localRotation = Quaternion.Euler(0, 0, _tilt * Mathf.Sin(angle * 0.7f));
        }
    }
}
