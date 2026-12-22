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

        /// <summary>지나가는 중에 또 바뀌면 글자만 바꾸고, 이미 나가는 중이면 이어서 다시 들어온다.</summary>
        public void Show(string text)
        {
            if (gameObject.activeSelf)
            {
                if (_time < _seconds * 0.6f)
                {
                    _text.text = text; // 아직 나가기 전이면 그 자리에서 바꿔 지금 지역과 어긋나지 않게 한다
                }
                else
                {
                    _waiting = text;
                }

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
            _time += Time.deltaTime;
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
