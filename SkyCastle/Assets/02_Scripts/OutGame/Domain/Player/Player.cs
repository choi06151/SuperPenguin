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

        public long Money { get; private set; }
        public long Intel { get; private set; }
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

        public void AcknowledgeSave(int version) => Version = version;

        public void Restore(PlayerSnapshot snapshot)
        {
            Money = snapshot.Money;
            Intel = snapshot.Intel;
            Version = snapshot.Version;
            Copy(snapshot.Upgrades, _upgrades);
            Copy(snapshot.Helpers, _helpers);
        }

        public PlayerSnapshot ToSnapshot() => new PlayerSnapshot
        {
            Money = Money,
            Intel = Intel,
            Version = Version,
            Upgrades = new Dictionary<string, int>(_upgrades),
            Helpers = new Dictionary<string, int>(_helpers),
        };

        private static void Copy(Dictionary<string, int> from, Dictionary<string, int> to)
        {
            to.Clear();
            foreach (var pair in from)
            {
                to[pair.Key] = pair.Value;
            }
        }
    }
}
