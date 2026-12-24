using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>상점 카드의 겉모습. 살 수 있으면 흰 종이에 노란 가격표, 없으면 회색 종이, 아직 열리지 않았으면 그림이 그림자로만 보인다.</summary>
    public sealed class CardLook : MonoBehaviour
    {
        [SerializeField] private Image _paper;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _tag;
        [Tooltip("레벨이 적힌 딱지. 없으면 비워 둔다")]
        [SerializeField] private Image _badge;
        [Tooltip("새로 열린 상품에 붙는 NEW 딱지")]
        [SerializeField] private GameObject _new;
        [Tooltip("종이와 가격표 위의 글자")]
        [SerializeField] private Text[] _texts;
        [Header("살 수 있을 때 / 없을 때")]
        [SerializeField] private Sprite _paperOn;
        [SerializeField] private Sprite _paperOff;
        [SerializeField] private Sprite _tagOn;
        [SerializeField] private Sprite _tagOff;
        [SerializeField] private Color _inkOn = Color.black;
        [SerializeField] private Color _inkOff = new Color(0.36f, 0.35f, 0.33f);
        [Tooltip("살 수 없는 카드의 그림 / 아직 열리지 않은 카드의 그림자")]
        [SerializeField] private Color _iconOff = new Color(1, 1, 1, 0.45f);
        [SerializeField] private Color _iconLocked = new Color(0, 0, 0, 0.35f);

        public void Show(bool affordable)
        {
            Apply(affordable, true);
            _icon.color = affordable ? Color.white : _iconOff;
        }

        public void ShowLocked()
        {
            Apply(false, false);
            _icon.color = _iconLocked;
        }

        /// <summary>새로 열린 상품이면 NEW 딱지를 붙인다.</summary>
        public void SetNew(bool isNew) => _new.SetActive(isNew);

        private void Apply(bool bright, bool priced)
        {
            var ink = bright ? _inkOn : _inkOff;
            _paper.sprite = bright ? _paperOn : _paperOff;
            _tag.sprite = bright ? _tagOn : _tagOff;
            _tag.gameObject.SetActive(priced);
            foreach (var text in _texts)
            {
                text.color = ink;
            }

            if (_badge != null)
            {
                _badge.gameObject.SetActive(priced);
                _badge.color = ink;
            }
        }
    }
}
