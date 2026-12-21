using System;
using SkyCastle.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>하단 탭 전환과 카드 연결. 탭 버튼과 페이지는 같은 순서로 지정한다.</summary>
    public sealed class ShopView : MonoBehaviour
    {
        [SerializeField] private Button[] _tabs;
        [SerializeField] private GameObject[] _pages;
        [SerializeField] private TalismanPanelView _talisman;
        [SerializeField] private Color _selectedColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private Color _normalColor = new Color(0.75f, 0.75f, 0.78f);

        public void Initialize(ShopItemFactory factory, GameState state, Action purchased, Func<Awaitable> enhance)
        {
            foreach (var card in GetComponentsInChildren<ShopCardView>(true))
            {
                var item = card.IsHelper ? factory.Helper(card.ItemId) : factory.Upgrade(card.ItemId);
                card.Bind(item, purchased);
            }

            _talisman.Initialize(state, enhance);
            for (var i = 0; i < _tabs.Length; i++)
            {
                var index = i;
                _tabs[i].onClick.AddListener(() => Show(index));
            }

            Show(0);
        }

        private void Show(int index)
        {
            for (var i = 0; i < _pages.Length; i++)
            {
                _pages[i].SetActive(i == index);
                _tabs[i].image.color = i == index ? _selectedColor : _normalColor;
            }
        }
    }
}
