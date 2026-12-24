using System;
using System.Collections.Generic;

namespace SkyCastle.Presentation
{
    /// <summary>상점의 탭과 카드.</summary>
    public interface IShopView
    {
        IReadOnlyList<IShopTab> Tabs { get; }
        IReadOnlyList<IUpgradeCard> UpgradeCards { get; }
        IReadOnlyList<IPartCard> PartCards { get; }
        IReadOnlyList<IPartCard> PieceCards { get; }

        /// <summary>탭을 골랐다.</summary>
        event Action<string> CategorySelected;

        /// <summary>강화 카드에서 손을 뗐다. 뒤 값은 게이지가 찬 만큼(0~1).</summary>
        event Action<string, float> BuyRequested;

        /// <summary>강화 카드의 게이지가 차는 동안과, 취소되어 0이 되었을 때.</summary>
        event Action<string, float> Charging;

        /// <summary>카드를 놓을 칸을 맞춘다. 끌어 놓는 카드면 dragCards장이 한 화면에 들어가게 좁히고 무대의 터치 면을 켠다. 0이면 강화 카드의 칸 크기.</summary>
        void Arrange(int dragCards);

        void ScrollToTop();
    }
}
