using System;
using System.Collections.Generic;

namespace SkyCastle.Presentation
{
    /// <summary>순위표 창과, 홈 화면에서 내 순위를 보여 주며 창을 여는 버튼.</summary>
    public interface IRankingView
    {
        IReadOnlyList<IRankRow> Rows { get; }

        /// <summary>목록 아래에 늘 보이는 내 줄.</summary>
        IRankRow Mine { get; }

        /// <summary>홈 화면에 있는 동안 순위를 다시 읽는 간격(초).</summary>
        float RefreshSeconds { get; }

        bool IsOpen { get; }

        /// <summary>순위표를 열었다.</summary>
        event Action Opened;

        /// <summary>닫기 버튼을 눌렀다.</summary>
        event Action Closed;

        /// <summary>목록에서 위에서 몇 번째(0부터) 줄을 눌렀다.</summary>
        event Action<int> RowClicked;

        void ScrollToTop();

        void ShowBadge(string text);

        /// <summary>제목 아래의 한 줄 안내.</summary>
        void ShowHint(string text);

        /// <summary>내 줄 대신 보이는 안내.</summary>
        void ShowNotice(string text);

        void SetAway(bool isAway);
    }
}
