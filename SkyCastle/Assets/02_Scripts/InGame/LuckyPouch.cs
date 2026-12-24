using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>
    /// 펭귄 목에 매달린 복주머니의 흔들림. 몸이 어느 쪽을 향하든 아래로 늘어지려 하고, 바람을 맞으면 뒤로 날린다.
    /// 그림은 UpgradeLook이 레벨에 맞춰 바꾼다.
    /// </summary>
    [DefaultExecutionOrder(100)] // 자세에 맞춰 목 자리가 정해진 다음에 움직인다
    public sealed class LuckyPouch : MonoBehaviour
    {
        [Tooltip("아래로 돌아오려는 힘과 흔들림이 잦아드는 정도")]
        [SerializeField] private float _pull = 90f;
        [SerializeField] private float _damping = 5f;
        [Tooltip("가장 빠를 때 뒤로 날리는 각도(도)와 그때 펄럭이는 각도, 빠르기")]
        [SerializeField] private float _windAngle = 50f;
        [SerializeField] private float _flutter = 9f;
        [SerializeField] private float _flutterSpeed = 22f;
        [Tooltip("몸이 1도 돌 때 주머니가 끌려가는 정도")]
        [Range(0, 1)] [SerializeField] private float _drag = 0.35f;
        [Tooltip("화면에서 1유닛 움직일 때 반대로 밀리는 각도(도)")]
        [SerializeField] private float _lag = 14f;
        [Tooltip("이 각도(도)를 넘게 젖혀지지는 않는다")]
        [SerializeField] private float _limit = 100f;
        [Tooltip("동전이 쏟아지는 주머니 입구")]
        [SerializeField] private Transform _mouth;

        private float _angle;
        private float _velocity;
        private float _bodyAngle;
        private float _bodyX;

        /// <summary>맞바람의 세기(0~1).</summary>
        public float Wind { get; set; }

        /// <summary>주머니 입구의 자리.</summary>
        public Vector3 Mouth => _mouth.position;

        private void OnEnable()
        {
            _angle = _velocity = 0;
            _bodyAngle = transform.parent.eulerAngles.z;
            _bodyX = transform.parent.position.x;
        }

        private void LateUpdate()
        {
            var body = transform.parent.eulerAngles.z;
            var x = transform.parent.position.x;
            _angle += Mathf.DeltaAngle(_bodyAngle, body) * _drag - (x - _bodyX) * _lag;
            _bodyAngle = body;
            _bodyX = x;

            var step = Mathf.Min(Time.deltaTime, 1f / 30);
            var rest = -Wind * (_windAngle + _flutter * Mathf.Sin(Time.time * _flutterSpeed));
            _velocity += ((rest - _angle) * _pull - _velocity * _damping) * step;
            _angle = Mathf.Clamp(_angle + _velocity * step, -_limit, _limit);
            transform.rotation = Quaternion.Euler(0, 0, _angle);
        }
    }
}
