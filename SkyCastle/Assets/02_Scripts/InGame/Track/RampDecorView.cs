using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>점프대 위에 얹힌 특별한 조각의 그림 하나.</summary>
    public sealed class RampDecorView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _back;
        [SerializeField] private SpriteRenderer _front;

        /// <summary>점프대 기준 위치와 각도에 놓는다. flip이면 좌우를 뒤집는다.</summary>
        public void Place(RampDecor decor, Vector2 position, float angle, bool flip, Color color)
        {
            transform.localPosition = position;
            transform.localRotation = Quaternion.Euler(0, 0, angle);
            Show(_back, decor.Back, flip, color);
            Show(_front, decor.Front, flip, color);
        }

        private static void Show(SpriteRenderer target, Sprite sprite, bool flip, Color color)
        {
            target.sprite = sprite;
            target.flipX = flip;
            target.color = color;
        }
    }
}
