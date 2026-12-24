using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>게임 화면 전체. 대기 중, 비행 중, 놀러 간 동안의 모습을 바꾼다.</summary>
    public interface IGameView : INoticeView
    {
        event Action LaunchRequested;

        /// <summary>화면 이동 화살표를 눌렀다. -1 왼쪽, 1 오른쪽.</summary>
        event Action<int> PanRequested;

        /// <summary>발사를 기다리는 동안 무대를 눌렀다. 위치는 화면 좌표.</summary>
        event Action<Vector2> StageClicked;

        /// <summary>날아가는 동안에는 상점과 발사 버튼을 숨긴다.</summary>
        void SetFlying(bool isFlying);

        /// <summary>놀러 간 동안에는 상점과 내 지갑을 숨기고, 무대를 누르거나 좌우로 둘러보는 것만 남긴다.</summary>
        void SetVisiting(bool isVisiting);

        /// <summary>착지했다. 표지판을 치우고 영수증과 내 지갑을 보여 준다.</summary>
        void ShowResult(string distance, string money, bool isRecord, IEnumerable<(string Reason, string Value)> lines, string note);
    }
}
