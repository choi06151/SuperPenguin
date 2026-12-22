using System;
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
        private bool _flying;
        private const int HintFlaps = 3; // 이만큼 날갯짓하면 안내를 치운다
        private bool _spinning;
        private string _flapHint;
        private const float SkyNoticeSeconds = 1f;
        private string _skyNotice;
        private float _skyNoticeUntil;
        private int _region;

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
            _category = view.Tabs.Length > 0 ? view.Tabs[0].Category : null;
            _progress.Failed += error => _view.ShowMessage($"저장 실패: {error.Message}");
            _progress.Restored += Refresh;
        }

        public void Buy(string id)
        {
            if (!_shop.TryBuy(id))
            {
                return;
            }

            if (id == MealId)
            {
                _view.PlaySound(_view.MealSound);
                _view.ShowMessage("냠냠! 더 무거워졌다");
            }

            Refresh();
            Save();
        }

        public void SelectCategory(string category)
        {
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
                    ? "끌어서 트랙에 붙이고, 누르면 해체\n점프대를 늘리면 자리도 늘어나요"
                    : MissingDataMessage("파츠"));
            }
        }

        private static string MissingDataMessage(string what) =>
            $"서버에 {what} 데이터가 없어요\nserver/sql/07_track_parts.sql을 Supabase에서 실행해 주세요";

        private void NotifyModes()
        {
            BuildModeChanged?.Invoke(PartMode);
            ShapeModeChanged?.Invoke(ShapeMode);
        }

        /// <summary>지금 점프대의 예상 기록을 물어보는 곳. pieceId를 주면 끝에 그 조각을 붙였을 때의 기록이다.</summary>
        public Func<string, FlightForecast> Forecast { get; set; }

        private string ShapeHint() => $"{ForecastText(Forecast(null))}\n끌어서 끝에 붙이고, 누르면 끝 조각 해체";

        private static string ForecastText(FlightForecast forecast) => forecast.FallsFromLoop
            ? "속력이 모자라 루프에서 떨어져요!"
            : $"예상 거리 {NumberFormat.Distance(forecast.Distance)}  높이 {NumberFormat.Distance(forecast.Height)}";

        /// <summary>끌고 있는 조각을 붙이면 예상 기록이 어떻게 바뀌는지 보여 준다.</summary>
        public void ShowPiecePreview(string id)
        {
            var now = Forecast(null);
            var next = Forecast(id);
            var steps = _build.RampStepsWith(id);
            var step = steps[steps.Count - 1];
            var gain = GainText(step);
            // 내리막은 혼자 붙이면 예상 거리가 줄어 보이므로, 다음 조각과 이어질 때의 이득을 함께 알려 준다.
            var comboHint = step.SpeedGain > 0 ? "\n다음에 오르막을 이으면 콤보!" : "";
            _view.ShowMessage(next.FallsFromLoop
                ? $"{gain}\n{ForecastText(next)}"
                : $"{gain}\n거리 {NumberFormat.Distance(now.Distance)} → {NumberFormat.Distance(next.Distance)}\n"
                    + $"높이 {NumberFormat.Distance(now.Height)} → {NumberFormat.Distance(next.Height)}{comboHint}");
        }

        /// <summary>끌던 조각을 치웠다.</summary>
        public void HidePiecePreview() => _view.ShowMessage(ShapeHint());

        /// <summary>카드에 적는 짧은 장점. 콤보가 되는 조각은 느낌표를 붙인다.</summary>
        private static string ShortGain(RampStep step)
        {
            var mark = step.Combo != RampCombo.None ? "!" : "";
            return step.SpeedGain > 0 ? $"속력{Percent(step.SpeedGain)}{mark}"
                : step.LiftGain > 0 ? $"점프{Percent(step.LiftGain)}{mark}"
                : step.PartGain > 0 ? $"파츠{Percent(step.PartGain)}" : $"돈{Percent(step.MoneyGain)}";
        }

        /// <summary>조각의 장점과 콤보.</summary>
        private static string GainText(RampStep step)
        {
            var combo = step.Combo == RampCombo.SkiJump ? "스키점프 콤보! "
                : step.Combo == RampCombo.Coaster ? "롤러코스터 콤보! " : "";
            if (step.SpeedGain > 0)
            {
                return $"{combo}속력 {Percent(step.SpeedGain)}";
            }

            if (step.LiftGain > 0)
            {
                return $"{combo}점프력 {Percent(step.LiftGain)}";
            }

            return step.PartGain > 0 ? $"여기 붙인 파츠 {Percent(step.PartGain)}" : $"돌면 돈 {Percent(step.MoneyGain)}";
        }

        public void ShowFlying()
        {
            _flying = true;
            _spinning = false;
            _region = 0;
            _flapHint = "화면을 마구 눌러 날갯짓!";
            _view.SetFlying(true);
            NotifyModes();
        }

        /// <summary>점프대 조각을 맨 끝에 붙인다. 붙이는 순간 돈이 나간다.</summary>
        public void AddPiece(string id)
        {
            var cost = _build.PieceCost(id);
            if (!_build.TryAddPiece(id))
            {
                _view.ShowMessage("돈이 모자라요");
                return;
            }

            var steps = _build.RampSteps;
            AfterShape($"{GainText(steps[steps.Count - 1])}  -{NumberFormat.Short(cost)}원");
        }

        /// <summary>맨 끝 조각을 뗀다. 뗄 때도 돈이 든다.</summary>
        public void RemoveLastPiece()
        {
            if (_build.Ramp.Pieces.Count == 0)
            {
                return;
            }

            if (_build.LastPieceHasPart)
            {
                _view.ShowMessage("끝 조각에 붙인 파츠를\n파츠 탭에서 먼저 떼 주세요");
                return;
            }

            var id = _build.Ramp.Pieces[_build.Ramp.Pieces.Count - 1];
            var cost = _build.PieceRemoveCost(id);
            if (!_build.TryRemoveLastPiece())
            {
                _view.ShowMessage("떼려면 돈이 더 필요해요");
                return;
            }

            AfterShape($"{_build.Find(id).Name} 해체  -{NumberFormat.Short(cost)}원");
        }

        private void AfterShape(string message)
        {
            RampChanged?.Invoke();
            Refresh();
            Save();
            _view.ShowMessage($"{message}\n{ShapeHint()}");
        }

        /// <summary>파츠를 장착 자리에 붙인다. 붙이는 순간 돈이 나간다.</summary>
        public void PlacePart(string id, PartSlot slot)
        {
            if (!_build.TryPlace(id, slot))
            {
                _view.ShowMessage(_build.Layout.Has(slot) ? "이미 파츠가 있어요" : "돈이 모자라요");
                return;
            }

            _view.ShowMessage($"{_build.Find(id).Name} 설치!\n{PartHint(id)}");
            AfterBuild();
        }

        /// <summary>붙인 파츠를 뗀다. 뗄 때도 돈이 든다.</summary>
        public void RemovePart(PartSlot slot)
        {
            var id = _build.Layout.IdAt(slot);
            if (id == null)
            {
                return;
            }

            var cost = _build.RemoveCost(id);
            if (!_build.TryRemove(slot))
            {
                _view.ShowMessage("떼려면 돈이 더 필요해요");
                return;
            }

            _view.ShowMessage($"{_build.Find(id).Name} 해체  -{NumberFormat.Short(cost)}원");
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

        /// <summary>비행 중 지금까지의 거리와 높이, 각각이 속한 지역·구간. 회전 문을 지났으면 바퀴 수도 보여 준다.</summary>
        public void ShowProgress(double distance, double height, double turns, int flaps)
        {
            _view.ShowMessage("");
            var region = _rules.DistanceZoneIndex(distance);
            if (region > _region)
            {
                _region = region;
                _view.ShowBanner($"{_rules.DistanceZoneName(distance)} 도착!");
            }

            var text = $"거리 {NumberFormat.Distance(distance)}  <size=44>{_rules.DistanceZoneName(distance)}</size>\n"
                + $"높이 {NumberFormat.Distance(height)}  <size=44>{_rules.HeightZoneName(height)}</size>";
            var notice = Time.time < _skyNoticeUntil ? _skyNotice
                : flaps < HintFlaps ? _flapHint
                : _spinning ? $"빙글빙글 {NumberFormat.Short((long)turns)}바퀴!" : null;
            _view.ShowDistance(notice != null ? $"<size=80>{text}</size>\n<size=64>{notice}</size>" : text);
        }

        /// <summary>날갯짓했다. 소리 높이를 조금씩 바꿔 연달아 눌러도 지루하지 않게 한다.</summary>
        public void ShowFlap() => _view.PlaySound(_view.FlapSound, UnityEngine.Random.Range(0.9f, 1.25f));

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
                    _view.PlaySound(_view.LandmarkSound);
                    break;
                default:
                    _skyNotice = $"{sky.Name}... 느려졌다";
                    _view.PlaySound(_view.FailSound);
                    break;
            }
        }

        private static string Percent(double ratio) => $"+{ratio * 100:0.#}%";

        /// <summary>360도 루프를 돌았거나, 속력이 모자라 떨어졌다.</summary>
        public void ShowLoop(bool cleared)
        {
            if (!cleared)
            {
                _flapHint = "루프에서 떨어졌다! 날갯짓!";
            }

            _view.ShowMessage(cleared ? "<size=110>한 바퀴!</size>" : "<size=90>속력이 모자라...</size>");
            _view.PlaySound(cleared ? _view.LoopSound : _view.FailSound);
        }

        /// <summary>펭귄이 파츠를 지나갔다.</summary>
        public void ShowPartPassed(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Speed:
                    _view.ShowMessage("<size=110>슈웅!</size>");
                    _view.PlaySound(_view.SpeedSound);
                    break;
                case PartKind.Spring:
                    _view.ShowMessage("<size=110>띠용!</size>");
                    _view.PlaySound(_view.SpringSound);
                    break;
                case PartKind.Spin:
                    _spinning = true;
                    _view.ShowMessage("<size=110>빙글빙글!</size>");
                    _view.PlaySound(_view.SpinSound);
                    break;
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
                default:
                    return "";
            }
        }

        /// <summary>착지 결과를 보여 주고 돈이 올라가는 연출까지 마친다. 끝나면 다음 발사를 받을 수 있다.</summary>
        public async Awaitable ShowResultAsync(FlightResult result)
        {
            var distanceRecord = result.IsBestDistance ? " 신기록!" : "";
            var heightRecord = result.IsBestHeight ? " 신기록!" : "";
            _view.ClearDistance();
            _view.ShowMessage($"거리 {NumberFormat.Distance(result.Report.Distance)}{distanceRecord}\n"
                + $"높이 {NumberFormat.Distance(result.Report.Height)}{heightRecord}\n"
                + $"+{NumberFormat.Short(result.Money)}원{BonusText(result)}");
            if (result.Report.Landmark != null)
            {
                _view.PlaySound(_view.LandmarkSound);
            }

            var after = _state.Player.Money;
            var before = Math.Max(0, after - result.Money);
            await _view.CountMoneyAsync(before, after, BestText(),
                money => $"{NumberFormat.Short(money)}원");
            await Awaitable.WaitForSecondsAsync(0.8f);
            Save();
        }

        /// <summary>기본 돈 말고 더 번 돈과 그 이유. 없으면 빈 글자.</summary>
        private static string BonusText(FlightResult result)
        {
            var text = "";
            var report = result.Report;
            if (report.Landmark != null)
            {
                text += $"\n<size=48>{report.Landmark}에 꽂혔다! +{NumberFormat.Short(result.LandingMoney)}원</size>";
            }

            if (result.SkyMoney > 0)
            {
                text += $"\n<size=48>하늘에서 주웠다! +{NumberFormat.Short(result.SkyMoney)}원</size>";
            }

            if (result.TrickMoney > 0)
            {
                var loops = report.Loops > 0 ? $"루프 {report.Loops}번 " : "";
                var turns = report.Turns > 0 ? $"회전 {NumberFormat.Short(report.Turns)}바퀴 " : "";
                text += $"\n<size=48>묘기! {loops}{turns}+{NumberFormat.Short(result.TrickMoney)}원</size>";
            }

            return text;
        }

        /// <summary>발사 전 모습으로 되돌린다.</summary>
        public void ShowReady()
        {
            _flying = false;
            _view.SetFlying(false);
            _view.ShowMessage("발사를 눌러 펭귄을 보내자!");
            Refresh();
            NotifyModes();
        }

        private string BestText() =>
            $"<size=36>최고 거리 {NumberFormat.Distance(_state.Player.Intel)}\n최고 높이 {NumberFormat.Distance(_state.Player.BestHeight)}</size>";

        public void ShowEndingIfEscaped(FlightResult result)
        {
            if (result.Escaped)
            {
                _view.ShowEnding();
            }
        }

        public void Refresh()
        {
            _view.ShowWallet($"{NumberFormat.Short(_state.Player.Money)}원", BestText());
            foreach (var tab in _view.Tabs)
            {
                tab.SetSelected(tab.Category == _category);
            }

            _view.ShowBuildPanels(PartMode, ShapeMode);
            foreach (var card in _view.PartCards)
            {
                var part = _build.Find(card.PartId);
                card.gameObject.SetActive(PartMode && part != null);
                if (part != null)
                {
                    card.Show(part.Name, $"{NumberFormat.Short(_build.PlaceCost(card.PartId))}원");
                }
            }

            foreach (var card in _view.ShapeCards)
            {
                var piece = _build.IsPiece(card.PartId) ? _build.Find(card.PartId) : null;
                card.gameObject.SetActive(ShapeMode && piece != null);
                if (piece != null)
                {
                    var steps = _build.RampStepsWith(card.PartId);
                    card.Show($"{piece.Name}\n{ShortGain(steps[steps.Count - 1])}", $"{NumberFormat.Short(_build.PieceCost(card.PartId))}원");
                    card.SetIconAngle((float)piece.EffectPerLevel);
                }
            }

            foreach (var card in _view.Cards)
            {
                var item = _shop.Find(card.ItemId);
                // 선택한 카테고리의 상품만 보인다. 기획 데이터에 없는 상품도 숨긴다.
                card.gameObject.SetActive(item != null && (_category == null || item.Category == _category));
                if (item == null)
                {
                    continue;
                }

                if (!_shop.IsUnlocked(card.ItemId))
                {
                    card.ShowLocked("???", $"{NumberFormat.Distance(item.UnlockIntel)} 도달 시 해금");
                    continue;
                }

                var cost = _shop.IsMax(card.ItemId) ? "MAX" : $"{NumberFormat.Short(_shop.Cost(card.ItemId))}원";
                card.Show($"{item.Name} Lv.{_state.Player.UpgradeLevel(card.ItemId)}", cost, _shop.CanBuy(card.ItemId));
            }
        }

        private async void Save() => await _progress.SaveAsync();
    }
}
