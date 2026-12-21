using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyCastle.Domain
{
    /// <summary>플레이어 애그리거트. 재화와 성장 상태는 이 클래스를 통해서만 바뀐다.</summary>
    public sealed class Player
    {
        // 정수 넘침 방지. 서버가 받는 최대값(2^62)보다 작다.
        public const long Limit = 1_000_000_000_000_000_000;

        private readonly Dictionary<string, int> _upgrades = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _helpers = new Dictionary<string, int>();

        public Player(PlayerSnapshot snapshot) => Restore(snapshot);

        public long Money { get; private set; }
        public long Intel { get; private set; }
        public int TalismanLevel { get; private set; }
        public int Version { get; private set; }

        public int UpgradeLevel(string id) => _upgrades.TryGetValue(id, out var level) ? level : 0;

        public int HelperLevel(string id) => _helpers.TryGetValue(id, out var level) ? level : 0;

        /// <summary>모든 강화와 조력자 레벨의 합.</summary>
        public int TotalLevels => _upgrades.Values.Sum() + _helpers.Values.Sum();

        public void EarnMoney(long amount) => Money = Math.Min(Limit, Money + Math.Clamp(amount, 0, Limit));

        public void EarnIntel(long amount) => Intel = Math.Min(Limit, Intel + Math.Clamp(amount, 0, Limit));

        public bool TrySpend(long cost)
        {
            if (cost < 0 || Money < cost)
            {
                return false;
            }

            Money -= cost;
            return true;
        }

        public void RaiseUpgrade(string id) => _upgrades[id] = UpgradeLevel(id) + 1;

        public void RaiseHelper(string id) => _helpers[id] = HelperLevel(id) + 1;

        public void AcknowledgeSave(int version) => Version = version;

        /// <summary>서버 판정을 반영한다. 요청 중에 번 돈은 남긴다.</summary>
        public void ApplyTalisman(PlayerSnapshot result, long moneyAtRequest)
        {
            Money = result.Money + Math.Max(0, Money - moneyAtRequest);
            TalismanLevel = result.TalismanLevel;
            Version = result.Version;
        }

        public void Restore(PlayerSnapshot snapshot)
        {
            Money = snapshot.Money;
            Intel = snapshot.Intel;
            TalismanLevel = snapshot.TalismanLevel;
            Version = snapshot.Version;
            Copy(snapshot.Upgrades, _upgrades);
            Copy(snapshot.Helpers, _helpers);
        }

        public PlayerSnapshot ToSnapshot() => new PlayerSnapshot
        {
            Money = Money,
            Intel = Intel,
            TalismanLevel = TalismanLevel,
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
