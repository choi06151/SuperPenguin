using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.InGame
{
    /// <summary>FloatingText 프리팹에 붙는다.</summary>
    public sealed class FloatingText : MonoBehaviour
    {
        private const float Lifetime = 0.8f;

        [SerializeField] private Text _text;
        [SerializeField] private float _riseSpeed = 110;

        private Action<FloatingText> _finished;
        private float _age;

        public void Initialize(Action<FloatingText> finished) => _finished = finished;

        public void Show(string message, Vector3 worldPosition, Color color)
        {
            _age = 0;
            _text.text = message;
            _text.color = color;
            transform.position = worldPosition;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            transform.localPosition += new Vector3(0, _riseSpeed * Time.deltaTime);
            var color = _text.color;
            color.a = 1 - Mathf.Clamp01((_age - 0.4f) / 0.4f);
            _text.color = color;
            if (_age >= Lifetime)
            {
                _finished(this);
            }
        }
    }
}
