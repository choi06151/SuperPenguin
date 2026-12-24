using System;
using System.Collections.Generic;
using System.Linq;
using SkyCastle.Domain;
using UnityEngine;
using SkyCastle.UseCases;

namespace SkyCastle.Presentation
{
    /// <summary>화면과 게임 상태를 잇는다.</summary>
    public sealed class GamePresenter
    {
        private readonly GameView _view;
        private readonly GameState _state;
        private readonly FlightRules _rules;
        private readonly ShopService _shop;
        private readonly ProgressService _progress;
        private readonly BuildService _build;
        private string _category;
        private const string PartCategory = "part";
        private const string ShapeCategory = "shape";
        private const string MealId = "body";
        private const string GoldId = "gold";
        private const string FlapId = "flap";
        private const string JetId = "jet";
        private FlightForecast _forecast; // 지금 강화로 발사하면 어디까지 가는가
        private bool _flying;
        private string _chargingId; // 게이지가 차고 있는 상품과 지금 살 레벨 수
        private int _chargingLevels;
        private const int HintFlaps = 3; // 이만큼 날갯짓하면 안내를 치운다
        private bool _spinning;
        private string _flapHint;
        private const float SkyNoticeSeconds = 1f;
        private const float BoostNoticeSeconds = 1.4f;
        private string _skyNotice;
        private float _skyNoticeUntil;
        private int _zone;
        private readonly HashSet<string> _fresh = new HashSet<string>(); // 새로 열렸는데 아직 보지 않은 상품
        private double _seen; // 여기까지의 해금은 이미 알렸다(최고 거리 m)
        private string _title; // 최고 거리로 받은 칭호
        private int _bestTier; // 접속한 뒤로 도달한 가장 높은 속도 단계

        /// <summary>파츠 탭이 열려 배치 모드가 되었는가 (빈 장착 자리 표시용).</summary>
        public event Action<bool> BuildModeChanged;

        /// <summary>붙인 파츠가 바뀌었다. 그림을 다시 그린다.</summary>
        public event Action LayoutChanged;

        /// <summary>점프대 탭이 열려 점프대를 만드는 모드가 되었는가 (화면을 옮겨 점프대를 보여 주기 위해).</summary>
        public event Action<bool> ShapeModeChanged;

        /// <summary>점프대 조각이 바뀌었다. 그림을 다시 그린다.</summary>
        public event Action RampChanged;

        public GamePresenter(GameView view, GameState state, FlightRules rules, ShopService shop, BuildService build,
            ProgressService progress)
        {
            _build = build;
            _view = view;
            _state = state;
            _rules = rules;
            _shop = shop;
            _progress = progress;
            _seen = state.Player.Intel;
            _title = rules.TitleOf(_seen);
            _category = view.Tabs.Length > 0 ? view.Tabs[0].Category : null;
            _progress.Failed += error => _view.ShowMessage($"저장 실패: {error.Message}");
            _progress.Restored += Refresh;
        }

        /// <summary>강화를 게이지(0~1)가 찬 만큼 산다. 산 레벨 수를 돌려준다.</summary>
        public int Buy(string id, float charge)
        {
            var bought = _shop.Buy(id, ChargedLevels(id, charge));
            if (bought == 0)
            {
                return 0;
            }

            _fresh.Remove(id);
            _view.PlaySound(id == MealId ? _view.MealSound : _view.UpgradeSound, UnityEngine.Random.Range(0.95f, 1.1f));
            Refresh();
            Save();
            return bought;
        }

        /// <summary>게이지가 찬 만큼의 레벨 수: 꽉 차면 살 수 있는 만큼 전부, 절반이면 그 절반. 적어도 한 레벨이다.</summary>
        private int ChargedLevels(string id, float charge) => Math.Max(1, Mathf.RoundToInt(_shop.Affordable(id) * charge));

        /// <summary>게이지가 차는 동안 지금 손을 떼면 몇 레벨을 얼마에 사는지 카드에 적는다.</summary>
        public void ShowCharging(string id, float charge)
        {
            var levels = ChargedLevels(id, charge);
            if (id == _chargingId && levels == _chargingLevels)
            {
                return; // 예상 기록 계산은 레벨 수가 바뀔 때만 한다
            }

            _chargingId = id;
            _chargingLevels = levels;
            ShowUpgradeCard(_view.Cards.First(x => x.ItemId == id), levels);
        }

        /// <summary>산 강화가 결과를 얼마나 키우는지 알려 준다. levels는 방금 산 레벨 수.</summary>
        public void ShowUpgraded(string id, int levels, FlightForecast before, FlightForecast after)
        {
            var title = $"<size=72>{_shop.Find(id).Name} Lv.{_state.Player.UpgradeLevel(id)}!</size>\n";
            var growth = Growth(before.Distance, after.Distance);
            var change = id == GoldId || id == FlapId ? EffectText(id, 1)
                : growth != null ? $"거리 <color=#F2C14E>{growth}</color>" : "";
            var bonus = id == JetId && _rules.JetCount > _rules.With(id, -levels).JetCount ? $"\n이제 {_rules.JetCount}번 분사!" : "";
            _view.ShowMessage(title + change + bonus);
        }

        /// <summary>카드에 적는 효과. levels레벨을 더 사면 결과가 얼마나 좋아지는가.</summary>
        private string EffectText(string id, int levels)
        {
            switch (id)
            {
                case GoldId:
                    return $"버는 돈 {MultiplierText(id, levels)}";
                case FlapId:
                    return $"날갯짓 힘 {MultiplierText(id, levels)}";
                case "tailwind":
                    return $"뒤에서 돌풍  {ResultText(id, levels)}";
                case "wing":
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

            var next = ForecastWith(_rules.With(id, levels));
            var distance = Growth(_forecast.Distance, next.Distance);
            return distance != null ? $"거리 {distance}" : "";
        }

        /// <summary>before에서 after로 얼마나 늘었는지. 1%도 안 늘었으면 null.</summary>
        private static string Growth(double before, double after)
        {
            var ratio = after / Math.Max(1, before);
            return ratio >= 2 ? $"{ratio:0.#}배!" : ratio >= 1.01 ? $"+{(ratio - 1) * 100:0}%" : null;
        }

        public void SelectCategory(string category)
        {
            if (category != _category)
            {
                ForgetFresh(_category);
            }

            _category = category;
            _view.ScrollShopToTop();
            Refresh();
            NotifyModes();
            if (ShapeMode)
            {
                _view.ShowMessage(_build.Pieces.Any() ? ShapeHint() : MissingDataMessage("점프대 조각"));
            }
            else if (PartMode)
            {
                _view.ShowMessage(_build.Parts.Any()
                    ? _build.Layout.Parts.Count > 0 ? "" : "끌어서 빈 자리에 붙여요\n같은 파츠는 합치고, 누르면 해체"
                    : MissingDataMessage("파츠"));
            }
            else
            {
                _view.ShowMessage(ReadyMessage());
            }
        }

        private static string MissingDataMessage(string what) =>
            $"서버에 {what} 데이터가 없어요\nserver/sql의 마지막 파일을 Supabase에서 실행해 주세요";

        private void NotifyModes()
        {
            BuildModeChanged?.Invoke(PartMode);
            ShapeModeChanged?.Invoke(ShapeMode);
        }

        /// <summary>지금 점프대의 예상 기록을 물어보는 곳.</summary>
        public Func<FlightForecast> Forecast { get; set; }

        /// <summary>몇 번째 조각을 그 조각으로 바꾸면(조각 수와 같으면 끝에 붙이면)의 예상 기록을 물어보는 곳.</summary>
        public Func<string, int, FlightForecast> ForecastPiece { get; set; }

        /// <summary>강화 상태가 달랐다면의 예상 기록을 물어보는 곳.</summary>
        public Func<IStageStats, FlightForecast> ForecastWith { get; set; }

        private static readonly Color MoneyPaper = new Color32(0xF2, 0xC1, 0x4E, 0xFF); // 펭귄 옆에 붙는 종이의 색: 돈, 속력, 그 밖의 파츠, 헛수고
        private static readonly Color SpeedPaper = new Color32(0x7F, 0xDC, 0xF5, 0xFF);
        private static readonly Color PartPaper = Color.white;
        private static readonly Color MissPaper = new Color32(0xD3, 0xD2, 0xCD, 0xFF);
        private const int ShapeGuidePieces = 3; // 이만큼 지으면 만드는 법 안내를 치운다
        private const double SmallGain = 1.01;
        private const double Tired = 0.8; // 점프대에서 이보다 느려지면 알려 준다
        private const float FlatExit = 8f; // 이 각도보다 낮게 끝나면 날아오르지 못한다

        /// <summary>한 번이라도 날려 봤으면 안내하지 않는다.</summary>
        private string ReadyMessage() => _state.Player.Intel > 0 ? "" : "발사를 눌러 펭귄을 보내자!";

        private string LockText(UpgradeDefinition item) => $"{NumberFormat.Distance(item.UnlockIntel)}부터";

        private string ShapeHint()
        {
            var forecast = Forecast();
            var count = _build.Ramp.Pieces.Count;
            var guide = count == 0 ? "카드를 톡톡 눌러 롤러코스터를 만들어요\n높이 올라가 가파르게 떨어질수록 빨라요!"
                : forecast.RampGain <= Tired ? "오르막에서 힘이 빠져요\n가파른 내리막을 넣어 빨라지게 해 봐요!"
                : AimsLow(forecast) ? "끝이 낮게 향해 있어요\n오르막으로 끝내면 날아올라요!"
                : count <= ShapeGuidePieces ? "누르면 끝에 붙고, 조각 위로 끌면 바꿔요(무료)\n빈 곳을 누르면 끝 조각 해체" : "";
            var warning = forecast.FallsFrom != null ? $"{FallText(forecast.FallsFrom.Value)}\n" : "";
            return $"{warning}<size=44>{guide}</size>";
        }

        private bool AimsLow(FlightForecast forecast) => _build.Ramp.Pieces.Count > 0 && forecast.FallsFrom == null && forecast.ExitAngle < FlatExit;

        private static string FallText(PieceKind kind) => $"속력이 모자라 {FallPlace(kind)}에서 떨어져요!";

        private static string FallPlace(PieceKind kind) =>
            kind == PieceKind.Gap ? "다리" : kind == PieceKind.BigLoop ? "큰 루프" : kind == PieceKind.Twist ? "회오리" : "루프";

        private static string Times(double ratio) => $"{NumberFormat.Decimal(Math.Round(ratio, ratio < 10 ? 2 : 0))}배";

        /// <summary>끌고 있는 조각을 at번째에 놓으면 어떻게 되는지 알려 준다.</summary>
        public void ShowPiecePreview(string id, int at)
        {
            var adding = at >= _build.Ramp.Pieces.Count;
            if (!adding && _build.IsHeldByPart(id, at))
            {
                _view.ShowMessage("파츠가 붙은 칸이에요\n파츠 탭에서 먼저 떼 주세요");
                return;
            }

            var next = ForecastPiece(id, at);
            if (next.FallsFrom != null)
            {
                _view.ShowMessage(FallText(next.FallsFrom.Value));
                return;
            }

            _view.ShowMessage($"{NameOf(id)} {(adding ? "붙이기" : "모양으로 바꾸기")}\n<size=44>{PieceTip(id, Forecast(), next)}</size>");
        }

        private string PieceTip(string id, FlightForecast now, FlightForecast next)
        {
            var angle = _build.PieceKindOf(id) == PieceKind.Slope ? _build.Find(id).EffectPerLevel : 0;
            if (angle > 0)
            {
                return next.RampGain < now.RampGain ? "높이 올라가야 그만큼 떨어질 수 있어요" : "";
            }

            if (angle < 0)
            {
                return next.RampGain < now.RampGain * SmallGain ? "바닥에 닿았어요! 먼저 올라가야 떨어져요"
                    : next.ExitAngle < FlatExit ? "빨라졌어요! 이제 오르막으로 날려 보내요" : "";
            }

            return _build.PieceKindOf(id) == PieceKind.Bowl && next.RampGain < now.RampGain ? "바닥이 가까워 얕아졌어요! 높은 곳에 붙여 봐요" : "";
        }

        /// <summary>끌던 조각을 치웠다.</summary>
        public void HidePiecePreview() => _view.ShowMessage(ShapeHint());

        public void ShowFlying()
        {
            _flying = true;
            ForgetFresh(_category);
            _spinning = false;
            _zone = 0;
            _flapHint = "화면을 마구 눌러 날갯짓!";
            _view.SetFlying(true);
            NotifyModes();
        }

        /// <summary>다른 펭귄에게 놀러 간다. 만들던 모드를 끄고 내 상점은 멈춘다. 돌아오면 ShowReady를 부른다.</summary>
        public void ShowAway()
        {
            _flying = true;
            NotifyModes();
        }

        /// <summary>점프대 조각을 at번째에 놓는다. 끝이면 새 칸을 사서 붙이고, 이미 있는 칸이면 돈 없이 모양만 바꾼다.</summary>
        public void PlacePiece(string id, int at)
        {
            if (at < _build.Ramp.Pieces.Count)
            {
                if (_build.TryReplacePiece(id, at))
                {
                    _view.PlaySound(_view.PlaceSound, 1.2f);
                    AfterShape($"{NameOf(id)} 모양으로 바꿨어요");
                }
                else if (_build.IsHeldByPart(id, at))
                {
                    Refuse("파츠가 붙은 칸이에요\n파츠 탭에서 먼저 떼 주세요");
                }
                else
                {
                    _view.ShowMessage(ShapeHint());
                }

                return;
            }

            var cost = _build.PieceCost(id);
            if (!_build.TryAddPiece(id))
            {
                Refuse("돈이 모자라요");
                return;
            }

            _fresh.Remove(id);
            _view.PlaySound(_view.PlaceSound);
            AfterShape($"{NameOf(id)}  -{NumberFormat.Short(cost)}원");
        }

        /// <summary>맨 끝 조각을 뗀다.</summary>
        public void RemoveLastPiece()
        {
            if (_build.Ramp.Pieces.Count == 0)
            {
                return;
            }

            if (_build.LastPieceHasPart)
            {
                Refuse("끝 조각에 붙인 파츠를\n파츠 탭에서 먼저 떼 주세요");
                return;
            }

            var id = _build.Ramp.Pieces[_build.Ramp.Pieces.Count - 1];
            var refund = _build.LastPieceRefund;
            _build.TryRemoveLastPiece();
            _view.PlaySound(_view.RemoveSound);
            AfterShape($"{NameOf(id)} 해체{RefundText(refund)}");
        }

        /// <summary>할 수 없는 일이다. 까닭을 알려 준다.</summary>
        private void Refuse(string reason)
        {
            _view.PlaySound(_view.DenySound);
            _view.ShowMessage(reason);
        }

        private void AfterShape(string message)
        {
            RampChanged?.Invoke();
            Refresh();
            Save();
            _view.ShowMessage($"<size=44>{message}</size>\n{ShapeHint()}");
        }

        private string NameOf(string id) => _build.Find(id)?.Name ?? id;

        private static string RefundText(double refund) => refund > 0 ? $"  +{NumberFormat.Short(refund)}원" : "";

        /// <summary>파츠를 장착 자리에 붙이거나, 같은 파츠와 합친다. 돈이 바로 나간다.</summary>
        public void PlacePart(string id, PartSlot slot)
        {
            if (!_build.TryPlace(id, slot))
            {
                Refuse(!_build.Layout.Has(slot) || _build.CanMerge(id, slot) ? "돈이 모자라요"
                    : _build.Layout.IdAt(slot) == id ? "더 합칠 수 없어요" : "다른 파츠가 있어요\n같은 파츠끼리만 합쳐져요");
                return;
            }

            _fresh.Remove(id);
            var level = _build.Layout.LevelAt(slot);
            _view.PlaySound(level > 1 ? _view.UpgradeSound : _view.PlaceSound, 0.9f + 0.1f * level); // 합칠수록 높아진다
            _view.ShowMessage(level > 1
                ? $"<size=72>합체! {NameOf(id)} Lv.{level}</size>\n{PartText(id, level - 1)} > <color=#F2C14E>{PartText(id, level)}</color>"
                : $"{NameOf(id)} 설치!\n{PartHint(id)}");
            AfterBuild();
        }

        /// <summary>파츠를 자리가 아닌 곳에 놓았다.</summary>
        public void ShowMissedSlot() => Refuse("슬라이드의 노란 + 자리에\n끌어다 놓아 주세요");

        /// <summary>붙인 파츠를 뗀다.</summary>
        public void RemovePart(PartSlot slot)
        {
            var id = _build.Layout.IdAt(slot);
            if (id == null)
            {
                return;
            }

            var refund = _build.PartRefund(slot);
            _build.TryRemove(slot);
            _view.PlaySound(_view.RemoveSound);
            _view.ShowMessage($"{NameOf(id)} 해체{RefundText(refund)}");
            AfterBuild();
        }

        private void AfterBuild()
        {
            LayoutChanged?.Invoke();
            Refresh();
            Save();
        }

        private bool PartMode => !_flying && _category == PartCategory;

        public bool IsShapeMode => ShapeMode;

        private bool ShapeMode => !_flying && _category == ShapeCategory;

        /// <summary>비행 중 지금까지의 거리와 그 지역. 높이는 숫자 대신 하늘 배경과 구간을 넘는 알림으로 느끼게 한다. 회전 문을 지났으면 바퀴 수도 보여 준다.</summary>
        public void ShowProgress(double distance, double height, double turns, int flaps)
        {
            _view.ShowMessage("");
            var region = _rules.DistanceZoneIndex(distance);
            var zone = _rules.HeightZoneIndex(height);
            if (zone > _zone)
            {
                _zone = zone;
                _view.ShowBanner($"{_rules.Heights.NameOf(zone)} 돌파!");
            }

            var places = _rules.Distances;
            _view.DistanceGauge.Show(places.PositionOf(distance), places.PositionOf(_state.Player.Intel), places.ArtOf,
                $"다음 {places.NameOf(region + 1)} {NumberFormat.Distance(places.StartOf(region + 1))}");

            var notice = Time.time < _skyNoticeUntil ? _skyNotice
                : flaps < HintFlaps ? _flapHint
                : _spinning ? $"{SpinText(turns)}!" : "";
            _view.ShowDistance(NumberFormat.Distance(distance), places.NameOf(region), notice);
        }

        /// <summary>날갯짓했다. 소리 높이를 조금씩 바꿔 연달아 눌러도 지루하지 않게 한다.</summary>
        public void ShowFlap() => _view.PlaySound(_view.FlapSound, UnityEngine.Random.Range(0.9f, 1.25f));

        /// <summary>한 단계 빨라졌다. 처음 도달한 단계만 글씨로 알리고, 그 뒤로는 소리와 고리 연출로 충분하다.</summary>
        public void ShowSpeedTier(int tier, string name)
        {
            _view.PlaySound(_view.BoomSound, 0.8f + 0.15f * tier);
            if (tier > _bestTier)
            {
                _bestTier = tier;
                _view.ShowBanner($"{name}!");
            }
        }

        /// <summary>강화나 구름이 거리를 늘려 주는 순간. meters는 덕분에 더 가는 거리.</summary>
        public void ShowBoost(BoostKind kind, double meters)
        {
            if (meters < 1)
            {
                return;
            }

            _skyNoticeUntil = Time.time + BoostNoticeSeconds;
            _skyNotice = $"<color=#F2C14E>{BoostCry(kind)}! +{NumberFormat.Distance(meters)}</color>";
            _view.PlaySound(kind == BoostKind.Jet ? _view.JetSound : kind == BoostKind.Cloud ? _view.CloudSound : _view.SpeedSound,
                kind == BoostKind.Wing ? 0.8f : 1);
        }

        private static string BoostCry(BoostKind kind)
        {
            switch (kind)
            {
                case BoostKind.Wind:
                    return "순풍 돌풍";
                case BoostKind.Wing:
                    return "날개 활공";
                case BoostKind.Jet:
                    return "제트 분사";
                default:
                    return "구름 점프";
            }
        }

        /// <summary>하늘에서 무언가에 부딪혔다.</summary>
        public void ShowSkyHit(SkyObject sky)
        {
            _skyNoticeUntil = Time.time + SkyNoticeSeconds;
            switch (sky.Kind)
            {
                case SkyKind.Up:
                    _skyNotice = $"{sky.Name}! 위로 붕!";
                    _view.PlaySound(_view.SpringSound);
                    break;
                case SkyKind.Forward:
                    _skyNotice = $"{sky.Name}! 앞으로 쌩!";
                    _view.PlaySound(_view.SpeedSound);
                    break;
                case SkyKind.Money:
                    _skyNotice = $"{sky.Name}! 돈 {Percent(sky.Power)}";
                    _view.PlaySound(_view.MoneySound);
                    break;
                default:
                    _skyNotice = $"{sky.Name}... 느려졌다";
                    _view.PlaySound(_view.FailSound);
                    break;
            }
        }

        private static string Percent(double ratio) => $"+{ratio * 100:0.#}%";

        /// <summary>루프·끊어진 다리를 지났거나, 속력이 모자라 떨어졌다.</summary>
        public void ShowSpan(PieceKind kind, bool cleared)
        {
            if (!cleared)
            {
                _flapHint = $"{FallPlace(kind)}에서 떨어졌다! 날갯짓!";
                _view.ShowMessage("<size=90>속력이 모자라...</size>");
                _view.PlaySound(_view.FailSound);
                return;
            }

            var (name, pitch) = BonusOf(kind);
            _view.ShowBonus($"{name}\n<size=38>돈 {Percent(_build.MoneyGainOf(kind))}</size>", MoneyPaper);
            _view.PlaySound(_view.LoopSound, pitch);
        }

        /// <summary>특별한 조각을 무사히 지났을 때 띄우는 말과 소리의 높이.</summary>
        private static (string Name, float Pitch) BonusOf(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.BigLoop:
                    return ("<size=60>초대형 360도 회전 보너스!!</size>", 0.8f);
                case PieceKind.Twist:
                    return ("빙글빙글 회오리 보너스!", 1.4f);
                case PieceKind.Hump:
                    return ("낙타등 점프 보너스!", 1.6f);
                case PieceKind.Gap:
                    return ("다리 건너기 보너스!", 1.2f);
                default:
                    return ("360도 회전 보너스!", 1);
            }
        }

        /// <summary>점프대의 긴 내리막을 다 내려왔거나 느려진 채로 끝났다. 많이 빨라질수록 크게 알린다.</summary>
        public void ShowDropped(double gain)
        {
            const double Huge = 2;
            if (gain < 1)
            {
                _view.ShowBonus($"힘이 빠졌다...\n<size=38>속력 {Times(gain)}</size>", MissPaper);
                return;
            }

            _view.ShowBonus($"{(gain >= Huge ? "<size=64>낙하 가속!!</size>" : "낙하 가속!")}\n<size=38>속력 {Times(gain)}</size>", SpeedPaper);
            _view.PlaySound(gain >= Huge ? _view.BoomSound : _view.SpeedSound, gain >= Huge ? 1.2f : 0.9f);
        }

        /// <summary>펭귄이 파츠를 지나갔다. effect는 그 자리에서 실제로 얻은 세기.</summary>
        public void ShowPartPassed(PartKind kind, double effect)
        {
            const double Useless = 0.01;
            effect = Math.Round(effect, 2); // 잠깐 보이는 글씨라 정수 %로 짧게
            switch (kind)
            {
                case PartKind.Speed:
                    ShowPartBonus(SpeedPaper, "가속 고리 보너스!", $"속력 {Percent(effect)}");
                    _view.PlaySound(_view.SpeedSound);
                    break;
                case PartKind.Tunnel when effect < Useless:
                    ShowPartBonus(MissPaper, "얼음 터널 헛바람...", "내리막에 붙여 줘요");
                    _view.PlaySound(_view.DenySound);
                    break;
                case PartKind.Tunnel:
                    ShowPartBonus(SpeedPaper, "얼음 터널 보너스!", $"속력 {Percent(effect)}");
                    _view.PlaySound(_view.TunnelSound);
                    break;
                case PartKind.Cannon when effect < Useless:
                    ShowPartBonus(MissPaper, "대포 헛방...", "오르막에 붙여 줘요");
                    _view.PlaySound(_view.DenySound);
                    break;
                case PartKind.Cannon:
                    ShowPartBonus(SpeedPaper, "<size=60>대포 발사 보너스!!</size>", $"속력 {Percent(effect)}");
                    _view.PlaySound(_view.CannonSound);
                    break;
                case PartKind.Spring:
                    ShowPartBonus(PartPaper, "스프링 점프 보너스!", PartText(kind, effect));
                    _view.PlaySound(_view.SpringSound);
                    break;
                case PartKind.Spin:
                    _spinning = true;
                    ShowPartBonus(PartPaper, "회전 문 보너스!", PartText(kind, effect));
                    _view.PlaySound(_view.SpinSound);
                    break;
                case PartKind.Cloud:
                    ShowPartBonus(PartPaper, "구름 도약대 보너스!", PartText(kind, effect));
                    _view.PlaySound(_view.CloudSound);
                    break;
                case PartKind.Magnet:
                    ShowPartBonus(PartPaper, "자석 보너스!", PartText(kind, effect));
                    _view.PlaySound(_view.MagnetSound);
                    break;
                case PartKind.Balloon:
                    ShowPartBonus(PartPaper, "풍선 보너스!", PartText(kind, effect));
                    _view.PlaySound(_view.BalloonSound);
                    break;
                case PartKind.Booster:
                    ShowPartBonus(PartPaper, "확성기 보너스!", PartText(kind, effect));
                    _view.PlaySound(_view.HornSound);
                    break;
            }
        }

        private void ShowPartBonus(Color paper, string name, string effect) => _view.ShowBonus($"{name}\n<size=38>{effect}</size>", paper);

        /// <summary>그 레벨 파츠의 효과를 짧게.</summary>
        private string PartText(string id, int level) => PartText(_build.KindOf(id), _build.EffectAt(id, level));

        private static string PartText(PartKind kind, double effect)
        {
            switch (kind)
            {
                case PartKind.Speed:
                    return $"속력 {Percent(effect)}";
                case PartKind.Spring:
                    return $"점프 {Percent(effect)}";
                case PartKind.Spin:
                    return $"회전 {Percent(effect)}";
                case PartKind.Magnet:
                    return $"끌힘 {Percent(effect)}";
                case PartKind.Balloon:
                    return $"떠 있기 {Percent(effect)}";
                case PartKind.Cloud:
                    return $"튕기기 {effect * 100:0}%";
                case PartKind.Tunnel:
                    return $"내리막 {Percent(effect)}";
                case PartKind.Cannon:
                    return $"오르막 {Percent(effect)}";
                case PartKind.Booster:
                    return $"옆 파츠 {Percent(effect)}";
                default:
                    return "";
            }
        }

        private string PartHint(string id)
        {
            switch (_build.KindOf(id))
            {
                case PartKind.Speed:
                    return "지나가면 빨라져요";
                case PartKind.Spring:
                    return "띠용! 더 높이 떠요";
                case PartKind.Spin:
                    return "빠르게 지날수록 많이 돌아 돈을 벌어요";
                case PartKind.Magnet:
                    return "하늘의 좋은 것이 끌려와요";
                case PartKind.Balloon:
                    return "풍선을 달고 천천히 떨어져요";
                case PartKind.Cloud:
                    return "땅에 닿으면 구름이 한 번 더 튕겨 줘요";
                case PartKind.Tunnel:
                    return "내리막에 붙여요. 가파를수록 빨라져요!";
                case PartKind.Cannon:
                    return "오르막에 붙여요. 가파를수록 세게 쏴요!";
                case PartKind.Booster:
                    return "바로 앞뒤 자리의 파츠가 세져요";
                default:
                    return "";
            }
        }

        /// <summary>착지 결과를 보여 주고 돈이 올라가는 연출까지 마친다. 끝나면 다음 발사를 받을 수 있다.</summary>
        public async Awaitable ShowResultAsync(FlightResult result)
        {
            _view.ShowMessage("");
            _view.ShowResult(NumberFormat.Distance(result.Report.Distance), $"+{NumberFormat.Short(result.Money)}원", result.IsBest,
                ResultLines(result), EndsDown() ? "점프대가 땅을 향해 끝나 날아오르지 못했다" : "");
            if (result.Report.Landmark != null)
            {
                _view.PlaySound(_view.LandmarkSound);
            }

            var after = _state.Player.Money;
            var before = Math.Max(0, after - result.Money);
            await _view.CountMoneyAsync(before, after, BestText(),
                money => $"{NumberFormat.Short(money)}원");
            await Awaitable.WaitForSecondsAsync(1.1f); // 펭귄이 빠져나와 정신을 차릴 때까지
            Save();
        }

        /// <summary>영수증에 적을 줄. 더 간 거리의 까닭이 먼저, 더 번 돈의 까닭이 나중이다. 티가 안 나는 것은 적지 않는다.</summary>
        private IEnumerable<(string, string)> ResultLines(FlightResult result)
        {
            var report = result.Report;
            if (!EndsDown() && (report.RampGain >= 1.1 || report.RampGain <= Tired))
            {
                yield return (report.RampGain > 1 ? "점프대 덕분에" : "점프대에서 힘 빠짐", $"속력 {Times(report.RampGain)}");
            }

            foreach (var (name, meters) in new[]
                { ("순풍", report.Boosts.Wind), ("날개", report.Boosts.Wing), ("제트", report.Boosts.Jet), ("구름", report.Boosts.Cloud) })
            {
                if (meters >= 1)
                {
                    yield return (name, $"+{NumberFormat.Distance(meters)}");
                }
            }

            if (report.Landmark != null)
            {
                yield return ($"{report.Landmark}에 꽂힘", MoneyLine(result.LandingMoney));
            }

            if (result.SkyMoney > 0)
            {
                yield return ("하늘에서 주움", MoneyLine(result.SkyMoney));
            }

            if (result.TrickMoney > 0)
            {
                var tricks = new List<string>();
                if (report.Loops > 0)
                {
                    tricks.Add($"루프 {report.Loops}번");
                }

                if (report.Turns > 0)
                {
                    tricks.Add(SpinText(report.Turns));
                }

                yield return (tricks.Count > 0 ? string.Join(" + ", tricks) : "묘기", MoneyLine(result.TrickMoney));
            }

            if (result.GoldMoney > 0)
            {
                yield return ("복주머니", MoneyLine(result.GoldMoney));
            }
        }

        /// <summary>돈 바퀴 수. 셀 수 있을 때만 숫자로 적고, 너무 많으면 얼마나 어지러운지로 말한다.</summary>
        private static string SpinText(double turns) =>
            turns < 100 ? $"{Math.Floor(turns):0}바퀴 회전" : turns < 1e4 ? "빙글빙글 회전" : turns < 1e7 ? "어질어질 회전" : "별이 보이는 회전";

        private static string MoneyLine(double money) => $"+{NumberFormat.Short(money)}원";

        private bool EndsDown()
        {
            var steps = _build.RampSteps;
            return steps.Count > 0 && steps[steps.Count - 1].Kind == PieceKind.Slope && steps[steps.Count - 1].Angle < 0;
        }

        /// <summary>발사 전 모습으로 되돌린다.</summary>
        public void ShowReady()
        {
            _flying = false;
            _view.SetFlying(false);
            _view.ShowMessage(ReadyMessage());
            FindUnlocks();
            Refresh();
            NotifyModes();
            ShowTitle();
        }

        /// <summary>최고 거리가 늘어 칭호가 바뀌었으면 알린다.</summary>
        private void ShowTitle()
        {
            var title = _rules.TitleOf(_state.Player.Intel);
            if (title != _title)
            {
                _title = title;
                _view.ShowAward(title, $"{NumberFormat.Distance(_state.Player.Intel)}를 날았기에\n이 상장을 줍니다");
                _view.PlaySound(_view.LandmarkSound);
            }
        }

        /// <summary>이번 비행으로 새로 열린 상품에 NEW 딱지를 붙인다.</summary>
        private void FindUnlocks()
        {
            var ids = _build.UnlockedBetween(_seen, _state.Player.Intel).Select(x => x.Id).ToList();
            _seen = _state.Player.Intel;
            if (ids.Count > 0)
            {
                _fresh.UnionWith(ids);
                _view.PlaySound(_view.LandmarkSound);
            }
        }

        /// <summary>그 탭의 새 상품을 다 보았다. 딱지를 뗀다.</summary>
        private void ForgetFresh(string category) => _fresh.RemoveWhere(id => TabOf(id) == category);

        /// <summary>그 상품이 놓인 상점 탭. 파츠와 조각은 category가 종류까지 담고 있다(part_spring, shape_loop).</summary>
        private string TabOf(string id) =>
            _build.IsPiece(id) ? ShapeCategory : _view.PartCards.Any(card => card.PartId == id) ? PartCategory : _build.Find(id).Category;

        private string BestText() =>
            $"최고 {NumberFormat.Distance(_state.Player.Intel)}";

        public void Refresh()
        {
            _view.ShowWallet($"{NumberFormat.Short(_state.Player.Money)}원", BestText());
            foreach (var tab in _view.Tabs)
            {
                tab.SetSelected(tab.Category == _category);
                tab.SetNew(tab.Category != _category && _fresh.Any(id => TabOf(id) == tab.Category));
            }

            _view.ShowBuildPanels(PartMode, ShapeMode);
            foreach (var card in _view.PartCards)
            {
                var part = _build.Find(card.PartId);
                card.gameObject.SetActive(PartMode && part != null);
                card.SetNew(_fresh.Contains(card.PartId));
                if (part != null && !_build.IsUnlocked(card.PartId))
                {
                    card.ShowLocked(LockText(part));
                }
                else if (part != null)
                {
                    card.Show(part.Name, PartText(card.PartId, 1), $"{NumberFormat.Short(_build.PlaceCost(card.PartId))}원", _build.CanAffordPart(card.PartId));
                }
            }

            foreach (var card in _view.ShapeCards)
            {
                var piece = _build.IsPiece(card.PartId) ? _build.Find(card.PartId) : null;
                card.gameObject.SetActive(ShapeMode && piece != null);
                card.SetNew(_fresh.Contains(card.PartId));
                if (piece != null && !_build.IsUnlocked(card.PartId))
                {
                    card.ShowLocked(LockText(piece));
                }
                else if (piece != null)
                {
                    card.Show(piece.Name, "", $"{NumberFormat.Short(_build.PieceCost(card.PartId))}원",
                        _build.CanAffordPiece(card.PartId));
                    card.SetIconAngle(_build.PieceKindOf(card.PartId) == PieceKind.Slope ? (float)piece.EffectPerLevel : 0);
                }
            }

            _chargingId = null;
            var upgrading = !PartMode && !ShapeMode;
            _forecast = upgrading ? ForecastWith(_rules) : default;
            foreach (var card in _view.Cards)
            {
                var item = _shop.Find(card.ItemId);
                // 선택한 카테고리의 상품만 보인다. 기획 데이터에 없는 상품도 숨긴다.
                card.gameObject.SetActive(item != null && (_category == null || item.Category == _category));
                card.SetNew(_fresh.Contains(card.ItemId));
                if (item == null || !upgrading)
                {
                    continue;
                }

                if (!_shop.IsUnlocked(card.ItemId))
                {
                    card.ShowLocked($"{NumberFormat.Distance(item.UnlockIntel)} 가면 열려요");
                    continue;
                }

                ShowUpgradeCard(card, 1);
            }
        }

        /// <summary>강화 카드에 이름과 레벨, levels레벨을 살 때의 효과와 값을 적는다.</summary>
        private void ShowUpgradeCard(ShopCardView card, int levels)
        {
            var id = card.ItemId;
            var cost = _shop.IsMax(id) ? "MAX" : $"{NumberFormat.Short(_shop.Cost(id, levels))}원";
            var more = levels > 1 ? $" <color=#C8543A>+{levels}</color>" : "";
            card.Show(_shop.Find(id).Name + more, $"Lv.{_state.Player.UpgradeLevel(id)}", EffectText(id, levels), cost, _shop.CanBuy(id));
        }

        private async void Save() => await _progress.SaveAsync();
    }
}
