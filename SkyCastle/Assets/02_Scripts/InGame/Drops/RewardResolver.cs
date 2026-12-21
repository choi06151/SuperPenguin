using SkyCastle.Domain;
using SkyCastle.Shared;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>착지 결과를 획득과 연출로 바꾼다.</summary>
    public sealed class RewardResolver : MonoBehaviour
    {
        private const int MaxComboBonus = 50;
        private const double ComboBonusStep = 0.02;

        [SerializeField] private HeadStrike _strike;
        [SerializeField] private ComboCounter _combo;
        [SerializeField] private FloatingTextSpawner _texts;
        [SerializeField] private Color _intelColor = new Color(0.85f, 0.15f, 0.45f);
        [SerializeField] private Color _moneyColor = new Color(0.55f, 0.33f, 0f);

        private IRewardReceiver _rewards;
        private ISoundPlayer _sound;

        public void Initialize(IRewardReceiver rewards, ISoundPlayer sound)
        {
            _rewards = rewards;
            _sound = sound;
        }

        public void Resolve(FallingDrop drop)
        {
            if (drop.HitsHead)
            {
                ResolveHead(drop);
            }
            else
            {
                ResolveGround(drop);
            }
        }

        private void ResolveHead(FallingDrop drop)
        {
            var bonus = 1.0;
            if (drop.FromPunch)
            {
                _combo.Add();
                bonus += Mathf.Min(_combo.Count, MaxComboBonus) * ComboBonusStep;
            }

            var amount = _rewards.EarnIntel(drop.Definition.Intel * drop.Weight * bonus);
            var position = drop.transform.position;
            _texts.Show("지능 +" + NumberFormat.Short(amount),
                position + drop.transform.parent.TransformVector(new Vector3(Random.Range(-70, 70), 30)), _intelColor);
            _strike.Strike(position);
        }

        private void ResolveGround(FallingDrop drop)
        {
            if (drop.FromPunch)
            {
                _combo.Break();
            }

            var amount = _rewards.EarnMoney(drop.Definition.Money * drop.Weight);
            _texts.Show("+" + NumberFormat.Short(amount) + "원", drop.transform.position, _moneyColor);
            _sound.Play(SoundId.Coin);
        }
    }
}
