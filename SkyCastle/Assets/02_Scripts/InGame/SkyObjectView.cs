using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    /// <summary>하늘에서 다가오는 것 하나. 자리는 펭귄을 기준으로 잰다.</summary>
    public sealed class SkyObjectView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private PopEffect _pop;
        [Tooltip("부딪힌 뒤 튕겨 나가는 속도(유닛/초)와 사라지기까지의 시간")]
        [SerializeField] private Vector2 _knock = new Vector2(3f, -7f);
        [SerializeField] private float _knockSeconds = 0.6f;
        [Tooltip("둥실거리는 폭(유닛)과 빠르기")]
        [SerializeField] private float _swayHeight = 0.15f;
        [SerializeField] private float _swaySpeed = 5f;

        private Vector2 _offset;
        private float _hitTime;

        public SkyObject Object { get; private set; }
        public bool Visible => gameObject.activeSelf;
        public bool Hit { get; private set; }
        public Vector2 Offset => _offset;

        public void Show(SkyObject sky, Sprite sprite, Vector2 offset)
        {
            Object = sky;
            Hit = false;
            _hitTime = 0;
            _offset = offset;
            _renderer.sprite = sprite;
            _renderer.color = Color.white;
            transform.rotation = Quaternion.identity;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>펭귄이 부딪혔다. 튕겨 나가며 사라진다.</summary>
        public void Knock()
        {
            Hit = true;
            _pop.Play();
        }

        /// <summary>move만큼 다가온다. 펭귄은 지금 penguin에 있다.</summary>
        public void Step(Vector2 move, Vector2 penguin)
        {
            if (Hit)
            {
                _hitTime += Time.deltaTime;
                move += _knock * Time.deltaTime;
                transform.Rotate(0, 0, -400 * Time.deltaTime);
                _renderer.color = new Color(1, 1, 1, 1 - _hitTime / _knockSeconds);
                if (_hitTime >= _knockSeconds)
                {
                    Hide();
                }
            }

            _offset += move;
            transform.position = penguin + _offset + Vector2.up * (_swayHeight * Mathf.Sin(Time.time * _swaySpeed));
        }
    }
}
