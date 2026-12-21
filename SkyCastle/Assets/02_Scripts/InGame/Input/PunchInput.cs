using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SkyCastle.InGame
{
    /// <summary>화면을 누른 것만 알린다.</summary>
    public sealed class PunchInput : MonoBehaviour, IPointerDownHandler
    {
        public event Action Pressed;

        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke();
    }
}
