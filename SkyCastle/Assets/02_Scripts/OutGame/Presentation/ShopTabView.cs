using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>상점 상단의 카테고리 탭 버튼. 카테고리는 upgrades 표의 category 값이다.</summary>
    public sealed class ShopTabView : MonoBehaviour
    {
        [SerializeField] private string _category;
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private Color _selectedColor = Color.white;
        [SerializeField] private Color _idleColor = new Color(0.72f, 0.68f, 0.6f);

        public string Category => _category;

        public void Bind(Action<string> select) => _button.onClick.AddListener(() => select(_category));

        public void SetSelected(bool selected) => _background.color = selected ? _selectedColor : _idleColor;
    }
}
