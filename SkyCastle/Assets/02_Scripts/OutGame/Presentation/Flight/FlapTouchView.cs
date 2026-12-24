using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SkyCastle.Presentation
{
    /// <summary>날아가는 동안 화면 전체를 덮는 투명한 터치 면. 누르는 순간마다 날갯짓한다.</summary>
    public sealed class FlapTouchView : MonoBehaviour, IPointerDownHandler
    {
        public event Action Pressed;

        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke();
    }
}
