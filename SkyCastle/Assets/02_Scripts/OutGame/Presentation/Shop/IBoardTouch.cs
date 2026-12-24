using System;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>카드를 끌어 무대에 놓거나, 무대에 붙인 것을 누르는 조작. 위치는 모두 화면 좌표.</summary>
    public interface IBoardTouch
    {
        event Action<string, Vector2> CardDragged;
        event Action<string, Vector2> CardDropped;

        /// <summary>끌지 않고 카드를 톡 눌렀다.</summary>
        event Action<string> CardTapped;

        /// <summary>파츠·점프대 탭에서 무대를 눌렀다.</summary>
        event Action<Vector2> BoardClicked;

        /// <summary>화면 좌표가 배치 터치 면(슬라이드가 보이는 영역) 안인가. 카드를 목록 위에서 놓으면 취소로 본다.</summary>
        bool IsOverBoard(Vector2 screenPoint);
    }
}
