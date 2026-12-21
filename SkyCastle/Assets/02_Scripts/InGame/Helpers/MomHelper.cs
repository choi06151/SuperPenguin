using SkyCastle.Domain;
using SkyCastle.Shared;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>등짝 스매싱: 잠시 획득량 증가.</summary>
    public sealed class MomHelper : HelperBehaviour
    {
        private const float BaseBuffSeconds = 5;

        [SerializeField] private RectTransform _strikePoint;

        private IRewardReceiver _rewards;
        private HeadStrike _strike;
        private IMomVoice _voice;
        private float _buff;

        public void Initialize(IStageStats stats, IRewardReceiver rewards, HeadStrike strike, IMomVoice voice)
        {
            Setup(stats, HelperIds.Mom);
            _rewards = rewards;
            _strike = strike;
            _voice = voice;
        }

        protected override void Act(int level, HelperDefinition definition)
        {
            _buff = BaseBuffSeconds + level;
            _rewards.SetBuff(definition.Power);
            _voice.Say($"등짝 스매싱!!\n획득량 {definition.Power}배", MomFace.Angry);
            _strike.Strike(_strikePoint.position);
        }

        protected override void OnFrame(int level, float timer)
        {
            if (_buff <= 0)
            {
                return;
            }

            _buff -= Time.deltaTime;
            if (_buff <= 0)
            {
                _rewards.SetBuff(1);
            }
        }
    }
}
