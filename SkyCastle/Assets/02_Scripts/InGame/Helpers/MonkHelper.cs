using SkyCastle.Domain;
using SkyCastle.Shared;
using UnityEngine;

namespace SkyCastle.InGame
{
    public sealed class MonkHelper : HelperBehaviour
    {
        [SerializeField] private GameObject _monk;
        [SerializeField] private RectTransform _jukbi;
        [SerializeField] private RectTransform _strikePoint;
        [SerializeField] private Color _textColor = new Color(0.11f, 0.1f, 0.12f);

        private IRewardReceiver _rewards;
        private HeadStrike _strike;
        private FloatingTextSpawner _texts;

        public void Initialize(IStageStats stats, IRewardReceiver rewards, HeadStrike strike, FloatingTextSpawner texts)
        {
            Setup(stats, HelperIds.Monk);
            _rewards = rewards;
            _strike = strike;
            _texts = texts;
        }

        protected override void Act(int level, HelperDefinition definition)
        {
            var amount = _rewards.EarnIntel(level * definition.Power);
            _texts.Show("정신차려! +" + NumberFormat.Short(amount), _strikePoint.position, _textColor);
            _strike.Strike(_strikePoint.position);
        }

        protected override void OnFrame(int level, float timer)
        {
            _monk.SetActive(level > 0);
            _jukbi.gameObject.SetActive(level > 0);
            var swing = Mathf.Clamp01(1 - (timer / 0.25f));
            _jukbi.localRotation = Quaternion.Euler(0, 0, -15 - (60 * swing));
        }
    }
}
