using SkyCastle.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.InGame
{
    public sealed class TreeView : MonoBehaviour
    {
        [SerializeField] private RectTransform _trunk;
        [SerializeField] private Image _canopy;
        [SerializeField] private Sprite[] _canopyStages;
        [SerializeField] private int _levelsPerStage = 2;

        private IStageStats _stats;
        private float _shake;

        public void Initialize(IStageStats stats) => _stats = stats;

        public void Shake() => _shake = 0.25f;

        private void Update()
        {
            if (_stats == null)
            {
                return;
            }

            _shake -= Time.deltaTime;
            var wobble = _shake > 0 ? Mathf.Sin(Time.time * 60) * _shake * 14 : 0;
            _canopy.rectTransform.localRotation = Quaternion.Euler(0, 0, wobble * 0.5f);
            _trunk.localRotation = Quaternion.Euler(0, 0, wobble * 0.3f);
            var stage = Mathf.Min(_stats.VarietyLevel / _levelsPerStage, _canopyStages.Length - 1);
            _canopy.sprite = _canopyStages[stage];
        }
    }
}
