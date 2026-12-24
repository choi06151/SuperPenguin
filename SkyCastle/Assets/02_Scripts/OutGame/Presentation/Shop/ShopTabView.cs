using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>상점 상단의 카테고리 탭 버튼. 카테고리는 upgrades 표의 category 값이다.</summary>
    public sealed class ShopTabView : MonoBehaviour, IShopTab
    {
        [SerializeField] private string _category;
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [Tooltip("고른 탭은 상점 판과 이어진 종이, 나머지는 판 뒤에 꽂힌 어두운 종이")]
        [SerializeField] private Sprite _selected;
        [SerializeField] private Sprite _idle;
        [SerializeField] private Text _title;
        [Tooltip("이 탭에 새로 열린 상품이 있으면 붙는 NEW 딱지")]
        [SerializeField] private GameObject _new;
        [SerializeField] private int _selectedSize = 48;
        [SerializeField] private int _idleSize = 38;

        public string Category => _category;

        public void Bind(Action<string> select) => _button.onClick.AddListener(() => select(_category));

        /// <summary>안에 새로 열린 상품이 있는지. 열어 둔 탭은 카드에 딱지가 보이므로 붙이지 않는다.</summary>
        public void SetNew(bool isNew) => _new.SetActive(isNew);

        public void SetSelected(bool isSelected)
        {
            _background.sprite = isSelected ? _selected : _idle;
            _background.SetNativeSize(); // 고른 탭이 더 크다. 아래쪽을 기준으로 놓여 있어 위로 자란다
            _title.fontSize = isSelected ? _selectedSize : _idleSize;
        }
    }
}
