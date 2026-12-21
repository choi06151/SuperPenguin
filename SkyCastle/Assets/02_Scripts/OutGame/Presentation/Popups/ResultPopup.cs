using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    public sealed class ResultPopup : MonoBehaviour
    {
        [SerializeField] private Text _title;
        [SerializeField] private Image _picture;
        [SerializeField] private Text _body;
        [SerializeField] private Button _close;

        public void Show(string title, string body, Sprite picture)
        {
            _title.text = title;
            _body.text = body;
            _picture.sprite = picture;
            gameObject.SetActive(true);
        }

        private void Awake() => _close.onClick.AddListener(() => gameObject.SetActive(false));
    }
}
