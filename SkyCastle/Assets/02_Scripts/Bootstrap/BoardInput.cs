using SkyCastle.Domain;
using SkyCastle.InGame;
using SkyCastle.Presentation;
using UnityEngine;

namespace SkyCastle.Bootstrap
{
    /// <summary>카드를 끌거나 무대를 누른 화면 위치를 파츠 자리나 점프대 칸으로 바꿔 상점에 넘긴다.</summary>
    internal sealed class BoardInput
    {
        private const int None = -1;

        private readonly IBoardTouch _touch;
        private readonly BuildBoard _board;
        private readonly RampView _rampView;
        private readonly StagePokes _pokes;
        private readonly StageRules _rules;
        private readonly PartShop _parts;
        private readonly RampShop _ramp;
        private bool _isBuildingRamp;
        private int _previewing = None; // 끌고 있는 조각이 놓일 자리

        public BoardInput(IBoardTouch touch, BuildBoard board, RampView rampView, StagePokes pokes, StageRules rules, PartShop parts, RampShop ramp)
        {
            _touch = touch;
            _board = board;
            _rampView = rampView;
            _pokes = pokes;
            _rules = rules;
            _parts = parts;
            _ramp = ramp;
            _ramp.Toggled += isOpen => _isBuildingRamp = isOpen;
            _touch.CardDragged += Drag;
            _touch.CardDropped += Drop;
            _touch.CardTapped += Tap;
            _touch.BoardClicked += Click;
        }

        private void Drag(string id, Vector2 position)
        {
            if (_ramp.Holds(id))
            {
                DragPiece(id, position);
            }
            else if (_board.TryGetSlot(position, out var slot))
            {
                _board.ShowPreview(id, slot, _rules.Parts.CanPlace(id, slot));
            }
            else
            {
                _board.HidePreview();
            }
        }

        private void DragPiece(string id, Vector2 position)
        {
            var at = _touch.IsOverBoard(position) ? _rampView.PieceAt(position) : None;
            if (at == _previewing)
            {
                return; // 예상 기록 계산은 놓일 자리가 바뀔 때 한 번씩만 한다
            }

            _previewing = at;
            if (at == None)
            {
                _rampView.HidePreview();
                _ramp.HidePreview();
                return;
            }

            _rampView.ShowPreview(_rules.Ramp.RampStepsWith(id, at), at);
            _ramp.ShowPreview(id, at);
        }

        private void Drop(string id, Vector2 position)
        {
            _board.HidePreview();
            _rampView.HidePreview();
            _previewing = None;
            if (_ramp.Holds(id))
            {
                DropPiece(id, position);
            }
            else if (_board.TryGetSlot(position, out var slot))
            {
                _parts.Place(id, slot);
            }
            else
            {
                _parts.ShowMissedSlot();
            }
        }

        private void DropPiece(string id, Vector2 position)
        {
            if (_touch.IsOverBoard(position))
            {
                _ramp.Place(id, _rampView.PieceAt(position));
            }
            else
            {
                _ramp.HidePreview();
            }
        }

        private void Tap(string id)
        {
            if (_ramp.Holds(id))
            {
                _ramp.Add(id); // 톡 누르면 끝에 바로 붙는다
            }
        }

        private void Click(Vector2 position)
        {
            if (_isBuildingRamp)
            {
                _ramp.RemoveLast();
            }
            else if (_board.TryGetSlot(position, out var slot))
            {
                _parts.Remove(slot);
            }
            else
            {
                _pokes.Poke(position);
            }
        }
    }
}
