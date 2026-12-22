using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>버튼과 카드의 움직임. 두근거림(크기)과 까딱임(각도), 눌렀을 때 통 튀기.</summary>
    public sealed class UiMotion : MonoBehaviour
    {
        [Tooltip("계속 두근거리는 크기(0.04면 4%)와 빠르기")]
        [SerializeField] private float _beat;
        [SerializeField] private float _beatSpeed = 5f;
        [Tooltip("가끔 까딱이는 각도와 그 간격(초)")]
        [SerializeField] private float _wiggle;
        [SerializeField] private float _wigglePeriod = 2.6f;
        [SerializeField] private float _wiggleSeconds = 0.45f;
        [Tooltip("튀는 세기와 시간(초)")]
        [SerializeField] private float _punch = 0.12f;
        [SerializeField] private float _punchSeconds = 0.25f;

        private float _offset;
        private float _punchTime = float.MaxValue;

        /// <summary>두근거림·까딱임을 켜고 끈다. 튀기는 언제나 된다.</summary>
        public bool Active { get; set; } = true;

        public void Punch() => _punchTime = 0;

        private void Awake() => _offset = Random.Range(0, _wigglePeriod); // 카드들이 한꺼번에 움직이지 않게

        private void OnDisable()
        {
            _punchTime = float.MaxValue;
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            _punchTime += Time.deltaTime;
            var t = Mathf.Clamp01(_punchTime / _punchSeconds);
            var scale = 1 + _punch * Mathf.Sin(t * Mathf.PI) + (Active ? _beat * Mathf.Sin(Time.time * _beatSpeed) : 0);
            var angle = 0f;
            var phase = Mathf.Repeat(Time.time + _offset, _wigglePeriod);
            if (Active && phase < _wiggleSeconds)
            {
                var w = phase / _wiggleSeconds;
                angle = _wiggle * Mathf.Sin(w * Mathf.PI * 4) * (1 - w);
            }

            transform.localScale = new Vector3(scale, scale, 1);
            transform.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
