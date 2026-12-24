using System;
using System.Collections.Generic;

namespace SkyCastle.Domain
{
    /// <summary>플레이어 애그리거트. 게임 규칙이 정해지면 여기에 동작을 추가한다.</summary>
    public sealed class Player
    {
        /// <summary>성장에는 끝이 없다. 이 값은 double이 무한대로 넘치지 않게 막는 안전장치일 뿐이다.</summary>
        public const double Limit = 1e300;

        private readonly Dictionary<string, int> _upgrades = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _helpers = new Dictionary<string, int>();

        public Player(PlayerSnapshot snapshot) => Restore(snapshot);

        public SlideLayout Layout { get; } = new SlideLayout();

        public RampLayout Ramp { get; } = new RampLayout();

        public double Money { get; private set; }
        public double Intel { get; private set; }
        public double BestHeight { get; private set; }
        public int Version { get; private set; }

        public int UpgradeLevel(string id) => _upgrades.TryGetValue(id, out var level) ? level : 0;

        public void RaiseUpgrade(string id) => _upgrades[id] = UpgradeLevel(id) + 1;

        public void EarnMoney(double amount) => Money = Math.Min(Limit, Money + Math.Clamp(amount, 0, Limit));

        public bool TrySpend(double cost)
        {
            if (cost < 0 || Money < cost)
            {
                return false;
            }

            Money -= cost;
            return true;
        }

        /// <summary>Intel 열은 이 게임에서 최고 거리(m)다.</summary>
        public void RaiseBest(double distance) => Intel = Math.Max(Intel, Math.Min(Limit, distance));

        public void RaiseBestHeight(double height) => BestHeight = Math.Max(BestHeight, Math.Min(Limit, height));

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
