using System;

namespace SkyCastle.Presentation
{
    /// <summary>다른 펭귄의 무대에 놀러 갔을 때의 화면.</summary>
    public interface IVisitView
    {
        /// <summary>강화를 적을 수 있는 칸 수.</summary>
        int GearCount { get; }

        event Action BackRequested;

        /// <summary>순위표에서 -1은 윗줄, 1은 아랫줄.</summary>
        event Action<int> StepRequested;

        void Show(string nickname, string record);

        void Hide();

        void ShowRecord(string text);

        /// <summary>index번째 강화 칸. 아직 없는 강화는 흐리게 적는다.</summary>
        void ShowGear(int index, string text, bool isOwned);

        void ShowTrack(string text);

        void ShowSteps(bool hasUpper, bool hasLower);
    }
}
