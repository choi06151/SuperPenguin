using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>새 지역 이름이 오른쪽에서 들어와 잠깐 머물고 왼쪽으로 나간다.</summary>
    public sealed class BannerView : MonoBehaviour
    {
        [SerializeField] private Text _text;
        [SerializeField] private float _seconds = 1.3f;
        [Tooltip("화면 밖까지의 거리")]
        [SerializeField] private float _travel = 1200f;

        private float _time;
        private string _waiting;

        [Tooltip("다음 글이 기다리고 있을 때 빨라지는 배율")]
        [SerializeField] private float _hurry = 1.7f;

        /// <summary>한 번에 하나만 보인다. 지나가는 중에 또 오면 서둘러 끝내고 이어서 들어온다. 여럿이 기다리면 마지막 것만 남는다.</summary>
        public void Show(string text)
        {
            if (gameObject.activeSelf)
            {
                _waiting = text == _text.text ? null : text;
                return;
            }

            Begin(text);
        }

        public void Hide()
        {
            _waiting = null;
            gameObject.SetActive(false);
        }

        private void Begin(string text)
        {
            _waiting = null;
            _text.text = text;
            _time = 0;
            Place();
            gameObject.SetActive(true);
        }

        private void Update()
        {
            _time += Time.deltaTime * (_waiting != null ? _hurry : 1);
            if (_time >= _seconds)
            {
                gameObject.SetActive(false);
                if (_waiting != null)
                {
                    Begin(_waiting);
                }

                return;
            }

            Place();
        }

        private void Place()
        {
            var t = _time / _seconds * 2 - 1; // -1 들어옴, 0 가운데, 1 나감
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(-t * t * t * _travel, rect.anchoredPosition.y);
        }
    }
}
