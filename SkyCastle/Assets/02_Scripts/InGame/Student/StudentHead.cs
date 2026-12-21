using SkyCastle.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.InGame
{
    /// <summary>머리 크기, 표정, 찌그러짐. 씬에 놓은 크기를 1레벨 기준으로 삼는다.</summary>
    public sealed class StudentHead : MonoBehaviour
    {
        private const float HitTime = 0.3f;
        private const int SmartCombo = 10;

        [SerializeField] private Image _image;
        [SerializeField] private Sprite _idle;
        [SerializeField] private Sprite _hitFace;
        [SerializeField] private Sprite _smart;

        private IStageStats _stats;
        private ComboCounter _combo;
        private Vector3 _baseScale;
        private float _hit;

        public void Initialize(IStageStats stats, ComboCounter combo)
        {
            _stats = stats;
            _combo = combo;
            _baseScale = transform.localScale;
        }

        /// <summary>머리 위쪽, 물건이 닿는 월드 위치.</summary>
        public Vector3 TopPosition
        {
            get
            {
                var rect = _image.rectTransform.rect;
                return transform.TransformPoint(new Vector3(rect.center.x, Mathf.Lerp(rect.yMin, rect.yMax, 0.8f)));
            }
        }

        public void Hit() => _hit = HitTime;

        private void Update()
        {
            if (_stats == null)
            {
                return;
            }

            _hit -= Time.deltaTime;
            _image.sprite = _hit > 0 ? _hitFace : _combo.Count >= SmartCombo ? _smart : _idle;
            var squash = _hit > 0 ? Mathf.Sin(_hit / HitTime * Mathf.PI) * 0.18f : Mathf.Sin(Time.time * 2) * 0.015f;
            var scale = _stats.HeadScale;
            transform.localScale = Vector3.Scale(_baseScale,
                new Vector3(scale * (1 + squash), scale * (1 - squash), 1));
        }
    }
}
