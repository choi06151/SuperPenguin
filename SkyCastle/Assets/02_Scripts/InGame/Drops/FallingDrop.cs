using System;
using SkyCastle.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.InGame
{
    /// <summary>FallingDrop 프리팹에 붙는다. 부모 기준 좌표로 떨어지고 착지를 알린다.</summary>
    public sealed class FallingDrop : MonoBehaviour
    {
        [SerializeField] private Image _image;
        [SerializeField] private float _minDuration = 0.55f;
        [SerializeField] private float _maxDuration = 0.75f;
        [SerializeField] private float _arcHeight = 60;

        private Action<FallingDrop> _landed;
        private Vector3 _from;
        private Vector3 _to;
        private float _time;
        private float _duration;
        private float _spin;

        public DropDefinition Definition { get; private set; }
        public bool HitsHead { get; private set; }
        public bool FromPunch { get; private set; }

        /// <summary>화면에 그리지 않은 낙하물까지 합친 개수.</summary>
        public float Weight { get; private set; }

        public void Initialize(Action<FallingDrop> landed) => _landed = landed;

        public void Launch(DropDefinition definition, Sprite sprite, Vector3 from, Vector3 to, bool hitsHead,
            bool fromPunch, float weight, float delay)
        {
            Definition = definition;
            HitsHead = hitsHead;
            FromPunch = fromPunch;
            Weight = weight;
            _from = from;
            _to = to;
            _time = -delay;
            _duration = UnityEngine.Random.Range(_minDuration, _maxDuration);
            _spin = UnityEngine.Random.Range(-360f, 360f);
            _image.sprite = sprite;
            transform.localPosition = from;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            var t = Mathf.Clamp01(_time / _duration);
            transform.localPosition = new Vector3(
                Mathf.Lerp(_from.x, _to.x, t),
                Mathf.Lerp(_from.y, _to.y, t * t) + (Mathf.Sin(t * Mathf.PI) * _arcHeight));
            transform.localRotation = Quaternion.Euler(0, 0, _spin * t);
            if (_time >= _duration)
            {
                _landed(this);
            }
        }
    }
}
