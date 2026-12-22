using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>씬에 놓인 강화 카드. 상품은 Item Id로 지정한다.</summary>
    public sealed class ShopCardView : MonoBehaviour
    {
        [SerializeField] private string _itemId;
        [SerializeField] private Text _title;
        [SerializeField] private Text _cost;
        [SerializeField] private Button _button;
        [Tooltip("살 수 있을 때 까딱이고, 사면 통 튄다")]
        [SerializeField] private UiMotion _motion;

        public string ItemId => _itemId;

        public void Bind(Action<string> buy) => _button.onClick.AddListener(() =>
        {
            _motion.Punch();
            buy(_itemId);
        });

        public void ShowLocked(string title, string hint) => Show(title, hint, false);

        public void Show(string title, string cost, bool enabled)
        {
            _title.text = title;
            _cost.text = cost;
            _button.interactable = enabled;
            _motion.Active = enabled;
        }
    }
}
