using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>씬에 놓인 카드 하나. Item Id로 어떤 상품인지 정한다.</summary>
    public sealed class ShopCardView : MonoBehaviour
    {
        private const float RefreshInterval = 0.2f;

        [SerializeField] private string _itemId;
        [SerializeField] private bool _isHelper;
        [SerializeField] private Button _button;
        [SerializeField] private Text _title;
        [SerializeField] private Text _detail;

        private IShopItem _item;
        private float _timer;

        public string ItemId => _itemId;
        public bool IsHelper => _isHelper;

        public void Bind(IShopItem item, Action purchased)
        {
            _item = item;
            _button.onClick.AddListener(() =>
            {
                if (_item.TryBuy())
                {
                    purchased();
                }

                Refresh();
            });
            Refresh();
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0)
            {
                Refresh();
            }
        }

        private void Refresh()
        {
            if (_item == null)
            {
                return;
            }

            _timer = RefreshInterval;
            var model = _item.Read();
            _title.text = model.Title;
            _detail.text = model.Detail;
            _button.interactable = model.CanBuy;
        }
    }
}
