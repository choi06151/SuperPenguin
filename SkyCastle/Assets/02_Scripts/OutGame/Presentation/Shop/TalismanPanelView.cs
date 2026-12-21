using System;
using SkyCastle.Domain;
using SkyCastle.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    public sealed class TalismanPanelView : MonoBehaviour
    {
        [SerializeField] private Text _info;
        [SerializeField] private Button _button;
        [SerializeField] private Text _buttonLabel;

        private GameState _state;
        private bool _busy;

        public void Initialize(GameState state, Func<Awaitable> enhance)
        {
            _state = state;
            _button.onClick.AddListener(async () =>
            {
                if (_busy)
                {
                    return;
                }

                _busy = true;
                _button.interactable = false;
                try
                {
                    await enhance();
                }
                finally
                {
                    _busy = false;
                }
            });
        }

        private void Update()
        {
            if (_state == null)
            {
                return;
            }

            var level = _state.Player.TalismanLevel;
            var current = _state.Catalog.FindTalisman(level);
            var next = _state.Catalog.FindTalisman(level + 1);

            var info = $"{Title(level)}\n획득 배수 x{current?.Multiplier ?? 1:0.0}";
            if (next != null)
            {
                info += $"\n다음 x{next.Multiplier:0.0}  |  성공 {next.SuccessRate:P0}\n실패하면 찢어집니다";
            }

            _info.text = info;
            _button.interactable = !_busy && next != null && _state.Player.Money >= next.Cost;
            _buttonLabel.text = next == null ? "최고 단계"
                : (level < 0 ? "부적 사기\n" : "강화하기\n") + NumberFormat.Short(next.Cost) + "원";
        }

        private static string Title(int level)
        {
            if (level < 0)
            {
                return "부적 없음";
            }

            if (level >= 10)
            {
                return "뉴턴의 부적 +10";
            }

            if (level >= 7)
            {
                return $"수석 부적 +{level}";
            }

            return level >= 4 ? $"합격 부적 +{level}" : $"수상한 부적 +{level}";
        }
    }
}
