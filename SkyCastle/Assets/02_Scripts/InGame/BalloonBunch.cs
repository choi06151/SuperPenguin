using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>풍선 파츠를 붙이고 날 때 펭귄 등에 매달리는 풍선 다발. 펭귄이 굴러도 늘 위로 떠 있다.</summary>
    public sealed class BalloonBunch : MonoBehaviour
    {
        [SerializeField] private Transform _penguin;
        [SerializeField] private GameObject[] _balloons;
        [Tooltip("펭귄 몸 가운데에서 끈이 묶인 곳까지(유닛)")]
        [SerializeField] private Vector2 _knot = new Vector2(-0.1f, 0.5f);
        [Tooltip("빨리 날수록 뒤로 눕는 각도와 흔들리는 각도, 빠르기")]
        [SerializeField] private Vector2 _lean = new Vector2(20f, 55f);
        [SerializeField] private float _sway = 7f;
        [SerializeField] private float _swaySpeed = 5f;

        /// <summary>count개를 매단다. 0이면 없앤다.</summary>
        public void Show(int count)
        {
            gameObject.SetActive(count > 0);
            for (var i = 0; i < _balloons.Length; i++)
            {
                _balloons[i].SetActive(i < count);
            }
        }

        /// <summary>펭귄을 따라간다. speed는 화면 속력(0~1).</summary>
        public void Follow(float speed)
        {
            var angle = Mathf.Lerp(_lean.x, _lean.y, speed) + _sway * Mathf.Sin(Time.time * _swaySpeed);
            transform.SetPositionAndRotation(_penguin.position + (Vector3)_knot, Quaternion.Euler(0, 0, angle));
        }
    }
}
