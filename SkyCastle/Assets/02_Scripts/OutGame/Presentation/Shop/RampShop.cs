using System;
using System.Linq;
using SkyCastle.Domain;

namespace SkyCastle.Presentation
{
    /// <summary>점프대 탭. 조각을 끝에 잇고, 이은 조각의 모양을 바꾸고, 끝에서부터 뗀다.</summary>
    public sealed class RampShop : ShopSection
    {
        private const int GuidePieces = 3; // 이만큼 지으면 만드는 법 안내를 치운다
        private const double SmallGain = 1.01;
        private const float FlatExit = 8f; // 이 각도보다 낮게 끝나면 날아오르지 못한다
        private const string HeldByPart = "파츠가 붙은 칸이에요\n파츠 탭에서 먼저 떼 주세요";

        private readonly RampService _ramp;

        public RampShop(ShopTools tools, RampService ramp)
            : base(tools) => _ramp = ramp;

        /// <summary>점프대 조각이 바뀌었다. 그림을 다시 그린다.</summary>
        public event Action RampChanged;

        public override string Category => "shape";

        public override int DragCards => View.PieceCards.Count;

        public override string Guide => _ramp.Pieces.Any() ? ShapeHint() : MissingDataMessage("점프대 조각");

        public override bool Holds(string id) => _ramp.IsPiece(id);

        public override void Refresh(bool isOpen)
        {
            foreach (var card in View.PieceCards)
            {
                if (!Prepare(card, isOpen))
                {
                    continue;
                }

                var id = card.ItemId;
                if (Items.IsUnlocked(id))
                {
                    card.Show(NameOf(id), "", NumberFormat.Money(_ramp.PieceCost(id)), _ramp.CanAffordPiece(id));
                    card.SetIconAngle((float)SlopeOf(id));
                }
                else
                {
                    card.ShowLocked($"{UnlockDistance(id)}부터");
                }
            }
        }

        /// <summary>끌고 있는 조각을 at번째에 놓으면 어떻게 되는지 알려 준다.</summary>
        public void ShowPreview(string id, int at)
        {
            var isAdding = at >= _ramp.Ramp.Pieces.Count;
            if (!isAdding && _ramp.IsHeldByPart(id, at))
            {
                Notices.ShowMessage(HeldByPart);
                return;
            }

            var next = Forecaster.Forecast(id, at);
            Notices.ShowMessage(next.FallsFrom != null ? FallText(next.FallsFrom.Value)
                : $"{NameOf(id)} {(isAdding ? "붙이기" : "모양으로 바꾸기")}\n<size=44>{PieceTip(id, Forecaster.Forecast(), next)}</size>");
        }

        /// <summary>끌던 조각을 치웠다.</summary>
        public void HidePreview() => Notices.ShowMessage(ShapeHint());

        /// <summary>조각을 끝에 붙인다.</summary>
        public void Add(string id) => Place(id, _ramp.Ramp.Pieces.Count);

        /// <summary>조각을 at번째에 놓는다. 끝이면 새 칸을 사서 붙이고, 이미 있는 칸이면 돈 없이 모양만 바꾼다.</summary>
        public void Place(string id, int at)
        {
            if (at < _ramp.Ramp.Pieces.Count)
            {
                Replace(id, at);
                return;
            }

            var cost = _ramp.PieceCost(id);
            if (!_ramp.TryAddPiece(id))
            {
                Refuse("돈이 모자라요");
                return;
            }

            News.Forget(id);
            Sounds.Play(SoundId.Place);
            NotifyRampChanged($"{NameOf(id)}  -{NumberFormat.Money(cost)}");
        }

        /// <summary>맨 끝 조각을 뗀다.</summary>
        public void RemoveLast()
        {
            var pieces = _ramp.Ramp.Pieces;
            if (pieces.Count == 0)
            {
                return;
            }

            if (_ramp.LastPieceHasPart)
            {
                Refuse("끝 조각에 붙인 파츠를\n파츠 탭에서 먼저 떼 주세요");
                return;
            }

            var id = pieces[pieces.Count - 1];
            var refund = _ramp.LastPieceRefund;
            _ramp.TryRemoveLastPiece();
            Sounds.Play(SoundId.Remove);
            NotifyRampChanged($"{NameOf(id)} 해체{RefundText(refund)}");
        }

        private void Replace(string id, int at)
        {
            if (_ramp.TryReplacePiece(id, at))
            {
                Sounds.Play(SoundId.Place, 1.2f);
                NotifyRampChanged($"{NameOf(id)} 모양으로 바꿨어요");
            }
            else if (_ramp.IsHeldByPart(id, at))
            {
                Refuse(HeldByPart);
            }
            else
            {
                Notices.ShowMessage(ShapeHint());
            }
        }

        private void NotifyRampChanged(string message)
        {
            RampChanged?.Invoke();
            NotifyChanged();
            Notices.ShowMessage($"<size=44>{message}</size>\n{ShapeHint()}");
        }

        /// <summary>지금 점프대에서 다음에 해 볼 만한 것.</summary>
        private string ShapeHint()
        {
            var forecast = Forecaster.Forecast();
            var warning = forecast.FallsFrom != null ? $"{FallText(forecast.FallsFrom.Value)}\n" : "";
            return $"{warning}<size=44>{BuildTip(forecast)}</size>";
        }

        private string BuildTip(FlightForecast forecast)
        {
            var count = _ramp.Ramp.Pieces.Count;
            if (count == 0)
            {
                return "카드를 톡톡 눌러 롤러코스터를 만들어요\n높이 올라가 가파르게 떨어질수록 빨라요!";
            }

            if (forecast.RampGain <= FlightTexts.Tired)
            {
                return "오르막에서 힘이 빠져요\n가파른 내리막을 넣어 빨라지게 해 봐요!";
            }

            if (forecast.FallsFrom == null && forecast.ExitAngle < FlatExit)
            {
                return "끝이 낮게 향해 있어요\n오르막으로 끝내면 날아올라요!";
            }

            return count <= GuidePieces ? "누르면 끝에 붙고, 조각 위로 끌면 바꿔요(무료)\n빈 곳을 누르면 끝 조각 해체" : "";
        }

        /// <summary>그 조각을 놓으면 결과가 now에서 next로 바뀐다. 알려 줄 것이 없으면 빈 글자.</summary>
        private string PieceTip(string id, FlightForecast now, FlightForecast next)
        {
            var angle = SlopeOf(id);
            if (angle > 0)
            {
                return next.RampGain < now.RampGain ? "높이 올라가야 그만큼 떨어질 수 있어요" : "";
            }

            if (angle < 0)
            {
                return next.RampGain < now.RampGain * SmallGain ? "바닥에 닿았어요! 먼저 올라가야 떨어져요"
                    : next.ExitAngle < FlatExit ? "빨라졌어요! 이제 오르막으로 날려 보내요" : "";
            }

            return _ramp.PieceKindOf(id) == PieceKind.Bowl && next.RampGain < now.RampGain ? "바닥이 가까워 얕아졌어요! 높은 곳에 붙여 봐요" : "";
        }

        /// <summary>경사 조각의 각도. 다른 조각은 0.</summary>
        private double SlopeOf(string id) => _ramp.PieceKindOf(id) == PieceKind.Slope ? Items.Effect(id) : 0;

        private static string FallText(PieceKind kind) => $"속력이 모자라 {FlightTexts.FallPlace(kind)}에서 떨어져요!";
    }
}
