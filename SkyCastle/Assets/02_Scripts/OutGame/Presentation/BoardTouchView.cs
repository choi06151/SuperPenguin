using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SkyCastle.Presentation
{
    /// <summary>배치 격자 영역을 덮는 투명한 터치 면. 붙인 파츠를 누르면 떼기 위해 쓴다.</summary>
    public sealed class BoardTouchView : MonoBehaviour, IPointerClickHandler
    {
        public event Action<Vector2> Clicked;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(eventData.position);
    }
}
