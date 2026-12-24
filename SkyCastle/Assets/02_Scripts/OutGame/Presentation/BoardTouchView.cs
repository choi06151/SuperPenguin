using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SkyCastle.Presentation
{
    /// <summary>무대를 덮는 투명한 터치 면. 붙인 파츠를 눌러 떼거나, 대기 중에 펭귄·해·펀치 기계를 누를 때 쓴다.</summary>
    public sealed class BoardTouchView : MonoBehaviour, IPointerClickHandler
    {
        public event Action<Vector2> Clicked;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(eventData.position);
    }
}
