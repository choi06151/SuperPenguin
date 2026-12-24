using System.Collections.Generic;
using System.Linq;
using SkyCastle.Domain;
using SkyCastle.UseCases;

namespace SkyCastle.Presentation
{
    /// <summary>상점의 틀: 어느 탭이 열려 있는지, 지갑과 NEW 딱지, 저장. 탭마다의 일은 ShopSection이 한다.</summary>
    public sealed class ShopPresenter
    {
        private readonly IShopView _view;
        private readonly IWalletView _wallet;
        private readonly INoticeView _notices;
        private readonly ISoundPlayer _sounds;
        private readonly GameState _state;
        private readonly NewItems _news;
        private readonly ProgressService _progress;
        private readonly IReadOnlyList<ShopSection> _sections;
        private string _category;
        private bool _isClosed; // 날아가는 중이거나 다른 펭귄에게 놀러 갔다

        public ShopPresenter(IShopView view, IWalletView wallet, INoticeView notices, ISoundPlayer sounds, GameState state, NewItems news,
            ProgressService progress, IReadOnlyList<ShopSection> sections)
        {
            _view = view;
            _wallet = wallet;
            _notices = notices;
            _sounds = sounds;
            _state = state;
            _news = news;
            _progress = progress;
            _sections = sections;
            _category = view.Tabs.Count > 0 ? view.Tabs[0].Category : null;
            _view.CategorySelected += Select;
            _progress.Failed += error => _notices.ShowMessage($"저장 실패: {error.Message}");
            _progress.Restored += Refresh;
            foreach (var section in _sections)
            {
                section.Changed += OnChanged;
            }
        }

        /// <summary>게임을 시작한다.</summary>
        /// <param name="greeting">처음 적을 말. 없으면 발사하는 법을 알려 준다.</param>
        public void Begin(string greeting)
        {
            _notices.ShowMessage(greeting ?? LaunchHint.First);
            Refresh();
        }

        /// <summary>상점을 닫는다. 만들던 모드도 꺼진다.</summary>
        public void Close()
        {
            _isClosed = true;
            NotifySections();
        }

        /// <summary>출발대로 돌아와 상점을 다시 연다. 그동안 새로 열린 상품이 있으면 알린다.</summary>
        public void Open()
        {
            _isClosed = false;
            _notices.ShowMessage(LaunchHint.For(_state.Player));
            if (_news.FindUnlocked())
            {
                _sounds.Play(SoundId.Landmark);
            }

            Refresh();
            NotifySections();
        }

        /// <summary>열어 둔 탭의 새 상품을 다 보았다. 딱지를 뗀다.</summary>
        public void MarkSeen()
        {
            var seen = _sections.FirstOrDefault(section => section.Category == _category);
            if (seen != null)
            {
                _news.ForgetWhere(seen.Holds);
            }
        }

        private void Select(string category)
        {
            if (category != _category)
            {
                MarkSeen();
            }

            _category = category;
            _view.ScrollToTop();
            Refresh();
            NotifySections();
            _notices.ShowMessage(_sections.First(IsOpen).Guide);
        }

        private void Refresh()
        {
            _wallet.Show(NumberFormat.Money(_state.Player.Money), NumberFormat.Best(_state.Player.Intel));
            foreach (var tab in _view.Tabs)
            {
                tab.SetSelected(tab.Category == _category);
                tab.SetNew(tab.Category != _category && _sections.Any(section => section.Category == tab.Category && _news.Any(section.Holds)));
            }

            _view.Arrange(_sections.FirstOrDefault(IsOpen)?.DragCards ?? 0);
            foreach (var section in _sections)
            {
                section.Refresh(IsOpen(section));
            }
        }

        private void NotifySections()
        {
            foreach (var section in _sections)
            {
                section.SetOpen(IsOpen(section));
            }
        }

        private bool IsOpen(ShopSection section) => !_isClosed && section.Category == _category;

        private void OnChanged()
        {
            Refresh();
            SaveAsync();
        }

        private async void SaveAsync() => await _progress.SaveAsync();
    }
}
