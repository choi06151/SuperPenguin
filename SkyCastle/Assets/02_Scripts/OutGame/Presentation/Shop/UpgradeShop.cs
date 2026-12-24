using System;
using System.Linq;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>강화 탭. 톡 누르면 한 레벨, 꾹 누르면 게이지가 찬 만큼 산다. 카드에는 사면 결과가 얼마나 좋아지는지 적는다.</summary>
    public sealed class UpgradeShop : ShopSection
    {
        private const string MealId = "body";
        private const string GoldId = "gold";
        private const string FlapId = "flap";
        private const string JetId = "jet";
        private const string TailwindId = "tailwind";
        private const string WingId = "wing";

        private readonly GameState _state;
        private readonly FlightRules _rules;
        private readonly ShopService _shop;
        private FlightForecast _forecast; // 지금 강화로 발사하면 어디까지 가는가
        private string _chargingId; // 게이지가 차고 있는 상품과 지금 살 레벨 수
        private int _chargingLevels;

        public UpgradeShop(ShopTools tools, GameState state, FlightRules rules, ShopService shop)
            : base(tools)
        {
            _state = state;
            _rules = rules;
            _shop = shop;
            View.BuyRequested += Buy;
            View.Charging += ShowCharging;
        }

        /// <summary>강화를 샀다. 무대를 새 강화에 맞춰 다시 그린다.</summary>
        public event Action Upgraded;

        public override string Category => "upgrade";

        public override string Guide => LaunchHint.For(_state.Player);

        public override bool Holds(string id) => Items.Find(id)?.Category == Category;

        public override void Refresh(bool isOpen)
        {
            _chargingId = null;
            _forecast = isOpen ? Forecaster.Forecast(_rules) : default;
            foreach (var card in View.UpgradeCards)
            {
                if (!Prepare(card, isOpen))
                {
                    continue;
                }

                if (Items.IsUnlocked(card.ItemId))
                {
                    ShowCard(card, 1);
                }
                else
                {
                    card.ShowLocked($"{UnlockDistance(card.ItemId)} 가면 열려요");
                }
            }
        }

        /// <summary>게이지(0~1)가 찬 만큼 사고, 결과가 얼마나 커지는지 알려 준다.</summary>
        private void Buy(string id, float charge)
        {
            var before = Forecaster.Forecast();
            var bought = _shop.Buy(id, ChargedLevels(id, charge));
            if (bought == 0)
            {
                return;
            }

            News.Forget(id);
            Sounds.Play(id == MealId ? SoundId.Meal : SoundId.Upgrade, UnityEngine.Random.Range(0.95f, 1.1f));
            NotifyChanged();
            Upgraded?.Invoke();
            ShowUpgraded(id, bought, before, Forecaster.Forecast());
        }

        /// <summary>게이지가 차는 동안 지금 손을 떼면 몇 레벨을 얼마에 사는지 카드에 적는다.</summary>
        private void ShowCharging(string id, float charge)
        {
            var levels = ChargedLevels(id, charge);
            if (id == _chargingId && levels == _chargingLevels)
            {
                return; // 예상 기록 계산은 레벨 수가 바뀔 때만 한다
            }

            _chargingId = id;
            _chargingLevels = levels;
            ShowCard(View.UpgradeCards.First(x => x.ItemId == id), levels);
        }

        /// <summary>게이지가 찬 만큼의 레벨 수: 꽉 차면 살 수 있는 만큼 전부, 절반이면 그 절반. 적어도 한 레벨이다.</summary>
        private int ChargedLevels(string id, float charge) => Math.Max(1, Mathf.RoundToInt(_shop.Affordable(id) * charge));

        /// <param name="levels">방금 산 레벨 수.</param>
        private void ShowUpgraded(string id, int levels, FlightForecast before, FlightForecast after)
        {
            var title = $"<size=72>{NameOf(id)} Lv.{_state.Player.UpgradeLevel(id)}!</size>\n";
            var growth = Growth(before.Distance, after.Distance);
            var change = id == GoldId || id == FlapId ? EffectText(id, 1)
                : growth != null ? $"거리 <color=#F2C14E>{growth}</color>" : "";
            var bonus = id == JetId && _rules.JetCount > _rules.With(id, -levels).JetCount ? $"\n이제 {_rules.JetCount}번 분사!" : "";
            Notices.ShowMessage(title + change + bonus);
        }

        /// <summary>카드에 이름과 레벨, levels레벨을 살 때의 효과와 값을 적는다.</summary>
        private void ShowCard(IUpgradeCard card, int levels)
        {
            var id = card.ItemId;
            var cost = _shop.IsMax(id) ? "MAX" : NumberFormat.Money(_shop.Cost(id, levels));
            var more = levels > 1 ? $" <color=#C8543A>+{levels}</color>" : "";
            card.Show(NameOf(id) + more, $"Lv.{_state.Player.UpgradeLevel(id)}", EffectText(id, levels), cost, _shop.CanBuy(id));
        }

        /// <summary>levels레벨을 더 사면 결과가 얼마나 좋아지는가.</summary>
        private string EffectText(string id, int levels)
        {
            switch (id)
            {
                case GoldId:
                    return $"버는 돈 {MultiplierText(id, levels)}";
                case FlapId:
                    return $"날갯짓 힘 {MultiplierText(id, levels)}";
                case TailwindId:
                    return $"뒤에서 돌풍  {ResultText(id, levels)}";
                case WingId:
                    return $"떨어질 때 활공  {ResultText(id, levels)}";
                case JetId:
                    return $"떨어질 때 {_rules.With(id, levels).JetCount}번 분사  {ResultText(id, levels)}";
                default:
                    return ResultText(id, levels);
            }
        }

        private string MultiplierText(string id, int levels)
        {
            var now = NumberFormat.Decimal(_rules.Compound(id));
            return _shop.IsMax(id) ? $"{now}배" : $"{now} > {NumberFormat.Decimal(_rules.With(id, levels).Compound(id))}배";
        }

        /// <summary>levels레벨을 더 샀을 때 예상 거리가 느는 정도.</summary>
        private string ResultText(string id, int levels)
        {
            if (_shop.IsMax(id))
            {
                return "";
            }

            var next = Forecaster.Forecast(_rules.With(id, levels));
            var distance = Growth(_forecast.Distance, next.Distance);
            return distance != null ? $"거리 {distance}" : "";
        }

        /// <summary>before에서 after로 얼마나 늘었는지. 1%도 안 늘었으면 null.</summary>
        private static string Growth(double before, double after)
        {
            var ratio = after / Math.Max(1, before);
            return ratio >= 2 ? $"{ratio:0.#}배!" : ratio >= 1.01 ? $"+{(ratio - 1) * 100:0}%" : null;
        }
    }
}
