using System;
using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>플레이어 애그리거트. 게임 규칙이 정해지면 여기에 동작을 추가한다.</summary>
    public sealed class Player
    {
        // 정수 넘침 방지. 서버가 받는 최대값(2^62)보다 작다.
        public const long Limit = 1_000_000_000_000_000_000;

        private readonly Dictionary<string, int> _upgrades = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _helpers = new Dictionary<string, int>();

        public Player(PlayerSnapshot snapshot) => Restore(snapshot);

        public SlideLayout Layout { get; } = new SlideLayout();

        public RampLayout Ramp { get; } = new RampLayout();

        public long Money { get; private set; }
        public long Intel { get; private set; }
        public long BestHeight { get; private set; }
        public int Version { get; private set; }

        public int UpgradeLevel(string id) => _upgrades.TryGetValue(id, out var level) ? level : 0;

        public void RaiseUpgrade(string id) => _upgrades[id] = UpgradeLevel(id) + 1;

        public void EarnMoney(long amount) => Money = Math.Min(Limit, Money + Math.Clamp(amount, 0, Limit));

        public bool TrySpend(long cost)
        {
            if (cost < 0 || Money < cost)
            {
                return false;
            }

            Money -= cost;
            return true;
        }

        /// <summary>Intel 열은 이 게임에서 최고 거리(m)다.</summary>
        public void RaiseBest(long distance) => Intel = Math.Max(Intel, Math.Min(Limit, distance));

        public void RaiseBestHeight(long height) => BestHeight = Math.Max(BestHeight, Math.Min(Limit, height));

        public void AcknowledgeSave(int version) => Version = version;

        public void Restore(PlayerSnapshot snapshot)
        {
            Money = snapshot.Money;
            Intel = snapshot.Intel;
            BestHeight = snapshot.BestHeight;
            Version = snapshot.Version;
            Copy(snapshot.Upgrades, _upgrades);
            Layout.ReadFrom(snapshot.Upgrades);
            Ramp.ReadFrom(snapshot.Upgrades);
            Copy(snapshot.Helpers, _helpers);
        }

        public PlayerSnapshot ToSnapshot()
        {
            var upgrades = new Dictionary<string, int>(_upgrades);
            Layout.WriteTo(upgrades);
            Ramp.WriteTo(upgrades);
            return new PlayerSnapshot
            {
                Money = Money,
                Intel = Intel,
                BestHeight = BestHeight,
                Version = Version,
                Upgrades = upgrades,
                Helpers = new Dictionary<string, int>(_helpers),
            };
        }

        private static void Copy(Dictionary<string, int> from, Dictionary<string, int> to)
        {
            to.Clear();
            foreach (var pair in from)
            {
                if (!SlideLayout.IsLayoutKey(pair.Key) && !RampLayout.IsLayoutKey(pair.Key))
                {
                    to[pair.Key] = pair.Value;
                }
            }
        }
    }
}
