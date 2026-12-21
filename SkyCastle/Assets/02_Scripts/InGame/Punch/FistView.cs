using SkyCastle.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.InGame
{
    public sealed class FistView : MonoBehaviour
    {
        private const int GlovePowerLevel = 10;
        private const float SwingTime = 0.14f;

        [SerializeField] private Image _image;
        [SerializeField] private Sprite _fist;
        [SerializeField] private Sprite _glove;
        [SerializeField] private Sprite _machine;
        [SerializeField] private Vector2 _punchOffset = new Vector2(-120, 0);

        private IStageStats _stats;
        private Vector2 _rest;
        private float _swing;

        public void Initialize(IStageStats stats)
        {
            _stats = stats;
            _rest = _image.rectTransform.anchoredPosition;
        }

        public void Swing() => _swing = SwingTime;

        private void Update()
        {
            if (_stats == null)
            {
                return;
            }

            var power = _stats.PowerLevel;
            _image.sprite = power >= AutoPuncher.MachinePowerLevel ? _machine
                : power >= GlovePowerLevel ? _glove : _fist;
            _swing -= Time.deltaTime;
            _image.rectTransform.anchoredPosition = _swing > 0 ? _rest + _punchOffset : _rest;
        }
    }
}
