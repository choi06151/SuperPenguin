using UnityEngine;

namespace SkyCastle.InGame
{
    public sealed class SlideView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _back;
        [SerializeField] private SpriteRenderer _front;
        [SerializeField] private SlidePath[] _stages;
        [Tooltip("슬라이드 높이기 몇 레벨마다 그림이 한 단계 높아지는가")]
        [SerializeField] private int _levelsPerStage = 5;

        private SlidePath _current;

        public int PointCount => _current.Points.Length;

        public void Show(int lengthLevel)
        {
            _current = _stages[Mathf.Clamp(lengthLevel / _levelsPerStage, 0, _stages.Length - 1)];
            _back.sprite = _current.Back;
            _front.sprite = _current.Front;
        }

        public Vector3 Point(int index) => transform.TransformPoint(_current.Points[index]);
    }
}
