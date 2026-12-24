using System;
using System.Collections.Generic;
using System.Threading;
using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>
    /// 순위표를 읽어 화면에 보여 주고, 내 순위가 바뀌면 알린다.
    /// 1등은 슈퍼 펭귄이고, 나머지는 최고 거리로 정해지는 칭호를 단다.
    /// </summary>
    public sealed class RankingPresenter : IHomeMenu
    {
        private const string FirstTitle = "슈퍼 펭귄";
        private const string VisitHint = "줄을 누르면 그 펭귄에게 놀러 가요";

        private readonly IRankingView _view;
        private readonly INoticeView _notices;
        private readonly ISoundPlayer _sounds;
        private readonly GameState _state;
        private readonly WorldMap _world;
        private readonly RankingService _service;
        private Leaderboard _board;
        private bool _loading;
        private bool _failed;
        private bool _away; // 날아가는 중이거나 다른 펭귄에게 놀러 갔다

        public RankingPresenter(IRankingView view, INoticeView notices, ISoundPlayer sounds, GameState state, WorldMap world,
            RankingService service)
        {
            _view = view;
            _notices = notices;
            _sounds = sounds;
            _state = state;
            _world = world;
            _service = service;
            _view.Opened += Open;
            _view.Closed += () => _sounds.Play(SoundId.Tap);
            _view.RowClicked += index => Picked?.Invoke(_board.Distance[index]);
            Draw();
        }

        /// <summary>내가 1등(슈퍼 펭귄)이 되었거나 1등에서 내려왔다.</summary>
        public event Action<bool> FirstChanged;

        /// <summary>놀러 갈 펭귄을 골랐다.</summary>
        public event Action<RankEntry> Picked;

        public bool IsOpen => _view.IsOpen;

        /// <summary>마지막으로 읽은 순위에서 내가 1등(슈퍼 펭귄)인가.</summary>
        public bool IsMeFirst => _board != null && _board.IsMeFirst;

        /// <summary>날아가거나 놀러 간 동안에는 순위를 새로 읽지 않는다.</summary>
        public void SetAway(bool isAway)
        {
            _away = isAway;
            _view.SetAway(isAway);
        }

        public void ShowHint(string text) => _view.ShowHint(text);

        /// <summary>목록에서 entry의 윗줄(-1)이나 아랫줄(1) 펭귄. 내 줄은 건너뛰고, 더 없으면 null이다.</summary>
        public RankEntry Neighbour(RankEntry entry, int direction)
        {
            var at = _board.Distance.IndexOf(entry) + direction;
            while (at >= 0 && at < _board.Distance.Count && IsMine(_board.Distance[at]))
            {
                at += direction;
            }

            return at >= 0 && at < _board.Distance.Count ? _board.Distance[at] : null;
        }

        public string TitleOf(RankEntry entry) => entry.Rank == 1 ? FirstTitle : _world.TitleOf(entry.Distance);

        /// <summary>홈 화면에 있는 동안 일정한 간격으로 순위를 다시 읽는다.</summary>
        public async Awaitable WatchAsync(CancellationToken cancellation)
        {
            while (!cancellation.IsCancellationRequested)
            {
                if (!_away)
                {
                    await RefreshAsync();
                }

                await Awaitable.WaitForSecondsAsync(_view.RefreshSeconds, cancellation);
            }
        }

        /// <summary>순위를 다시 읽는다. 읽는 동안 발사하거나 놀러 갔으면 알림은 다음번으로 미룬다.</summary>
        public async Awaitable RefreshAsync()
        {
            if (_loading)
            {
                return;
            }

            _loading = true;
            try
            {
                var board = await _service.LoadLeaderboardAsync();
                _failed = false;
                if (_away)
                {
                    return;
                }

                var before = _board;
                _board = board;
                Draw();
                Announce(before);
            }
            catch (ServiceException)
            {
                _failed = true;
                Draw();
            }
            finally
            {
                _loading = false;
            }
        }

        private void Announce(Leaderboard before)
        {
            var isFirst = _board.IsMeFirst;
            var wasFirst = before != null && before.IsMeFirst;
            if (isFirst != wasFirst)
            {
                FirstChanged?.Invoke(isFirst);
            }

            if (before == null || _board.Me == null)
            {
                return; // 막 접속했거나 순위에 없으면 알릴 변화가 없다
            }

            if (isFirst && !wasFirst)
            {
                _sounds.Play(SoundId.Landmark);
                _notices.ShowFirstPlace();
            }
            else if (wasFirst && !isFirst)
            {
                _sounds.Play(SoundId.Fail);
                _notices.ShowBanner("1등을 빼앗겼다!");
                _notices.ShowMessage($"지금 1등은 {NumberFormat.Distance(_board.Distance[0].Distance)}\n더 멀리 날아 되찾자!");
            }
            else if (before.Me != null && _board.Me.Rank < before.Me.Rank)
            {
                _sounds.Play(SoundId.Upgrade);
                _notices.ShowBanner($"{_board.Me.Rank}위로 올라섰다!");
            }
        }

        private async void Open()
        {
            _sounds.Play(SoundId.Tap);
            Draw();
            ShowHint(VisitHint);
            _view.ScrollToTop();
            await RefreshAsync();
        }

        private void Draw()
        {
            var me = _board?.Me;
            _view.ShowBadge(me != null ? $"{me.Rank}위 {TitleOf(me)}" : _world.TitleOf(_state.Player.Intel));
            var entries = _board == null ? new List<RankEntry>() : _board.Distance;
            for (var i = 0; i < _view.Rows.Count; i++)
            {
                if (i < entries.Count)
                {
                    Show(_view.Rows[i], entries[i]);
                }
                else
                {
                    _view.Rows[i].Hide();
                }
            }

            if (me != null)
            {
                Show(_view.Mine, me);
            }
            else
            {
                _view.Mine.Hide();
            }

            _view.ShowNotice(me != null ? "" : _failed ? "순위를 불러오지 못했어요" : _board == null ? "불러오는 중..."
                : "한 번 날면 순위에 올라요");
        }

        private void Show(IRankRow row, RankEntry entry) =>
            row.Show(entry.Rank, entry.Nickname, TitleOf(entry), NumberFormat.Distance(entry.Distance), entry.Rank == 1, IsMine(entry));

        private bool IsMine(RankEntry entry) => _board.Me != null && entry.Rank == _board.Me.Rank;
    }
}
