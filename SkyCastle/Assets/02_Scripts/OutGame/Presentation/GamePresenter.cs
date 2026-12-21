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
        private bool _flying;

        /// <summary>파츠 탭이 열려 배치 모드가 되었는가 (격자 안내선 표시용).</summary>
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
            else if (PartMode && !_build.Parts.Any())
            {
                _view.ShowMessage(MissingDataMessage("파츠"));
            }
        }

        private static string MissingDataMessage(string what) =>
            $"서버에 {what} 데이터가 없어요\nserver/sql/03_unlock.sql을 Supabase에서 실행해 주세요";

        private void NotifyModes()
        {
            BuildModeChanged?.Invoke(PartMode);
            ShapeModeChanged?.Invoke(ShapeMode);
        }

        private string ShapeHint() =>
            $"점프대 조각 {_build.Ramp.Pieces.Count}/{_build.MaxPieces}\n꾹 눌러 끌어서 붙이고, 누르면 끝 조각 해체";

        public void ShowFlying()
        {
            _flying = true;
            _view.SetFlying(true);
            NotifyModes();
        }

        /// <summary>점프대 조각을 맨 끝에 붙인다. 붙이는 순간 돈이 나간다.</summary>
        public void AddPiece(string id)
        {
            if (_build.IsRampFull)
            {
                _view.ShowMessage("점프대가 가득 찼어요");
                return;
            }

            var cost = _build.PieceCost(id);
            if (!_build.TryAddPiece(id))
            {
                _view.ShowMessage("돈이 모자라요");
                return;
            }

            AfterShape($"{_build.Find(id).Name} 설치  -{NumberFormat.Short(cost)}원");
        }

        /// <summary>맨 끝 조각을 뗀다. 뗄 때도 돈이 든다.</summary>
        public void RemoveLastPiece()
        {
            if (_build.Ramp.Pieces.Count == 0)
            {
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

        /// <summary>파츠를 칸에 붙인다. 붙이는 순간 돈이 나간다.</summary>
        public void PlacePart(string id, PartCell cell)
        {
            if (!_build.TryPlace(id, cell))
            {
                _view.ShowMessage(_build.Layout.Has(cell) ? "이미 파츠가 있어요" : "돈이 모자라요");
                return;
            }

            _view.ShowMessage($"{_build.Find(id).Name} 설치!");
            AfterBuild();
        }

        /// <summary>붙인 파츠를 뗀다. 뗄 때도 돈이 든다.</summary>
        public void RemovePart(PartCell cell)
        {
            var id = _build.Layout.IdAt(cell);
            if (id == null)
            {
                return;
            }

            var cost = _build.RemoveCost(id);
            if (!_build.TryRemove(cell))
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

        public void ShowDistance(double distance) =>
            _view.ShowDistance(NumberFormat.Distance(distance), _rules.ZoneName(distance));

        /// <summary>착지 결과를 보여 주고 돈이 올라가는 연출까지 마친다. 끝나면 다음 발사를 받을 수 있다.</summary>
        public async Awaitable ShowResultAsync(FlightResult result)
        {
            var record = result.IsBest ? "  신기록!" : "";
            _view.ClearDistance();
            _view.ShowMessage($"{NumberFormat.Distance(result.Distance)} 날았다{record}\n+{NumberFormat.Short(result.Money)}원");
            var after = _state.Player.Money;
            var before = Math.Max(0, after - result.Money);
            await _view.CountMoneyAsync(before, after, $"최고 {NumberFormat.Distance(_state.Player.Intel)}",
                money => $"{NumberFormat.Short(money)}원");
            await Awaitable.WaitForSecondsAsync(0.8f);
            Save();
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

        public void ShowEndingIfEscaped(FlightResult result)
        {
            if (result.Escaped && result.IsBest)
            {
                _view.ShowEnding();
            }
        }

        public void Refresh()
        {
            _view.ShowWallet($"{NumberFormat.Short(_state.Player.Money)}원",
                $"최고 {NumberFormat.Distance(_state.Player.Intel)}");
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
                    card.Show(piece.Name, _build.IsRampFull ? "가득 참" : $"{NumberFormat.Short(_build.PieceCost(card.PartId))}원");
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
