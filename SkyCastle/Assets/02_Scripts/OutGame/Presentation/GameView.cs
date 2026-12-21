using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>게임 화면의 글자와 버튼.</summary>
    public sealed class GameView : MonoBehaviour
    {
        [SerializeField] private Text _money;
        [SerializeField] private Text _best;
        [SerializeField] private Text _distance;
        [SerializeField] private Text _message;
        [SerializeField] private Button _launch;
        [SerializeField] private ShopCardView[] _cards;
        [SerializeField] private GameObject _shop;
        [SerializeField] private GameObject _ending;
        [SerializeField] private Button _endingClose;

        public ShopCardView[] Cards => _cards;

        public void Bind(Action launch, Action<string> buy)
        {
            _launch.onClick.AddListener(() => launch());
            _endingClose.onClick.AddListener(() => _ending.SetActive(false));
            foreach (var card in _cards)
            {
                card.Bind(buy);
            }
        }

        public void ShowWallet(string money, string best)
        {
            _money.text = money;
            _best.text = best;
        }

        public void ShowDistance(string distance, string zone) => _distance.text = $"{distance}\n<size=44>{zone}</size>";

        public void ShowMessage(string message) => _message.text = message;

        /// <summary>날아가는 동안에는 상점과 발사 버튼을 숨긴다.</summary>
        public void SetFlying(bool flying)
        {
            _shop.SetActive(!flying);
            if (flying)
            {
                _message.text = "";
            }
            else
            {
                _distance.text = "";
            }
        }

        public void ShowEnding() => _ending.SetActive(true);
    }
}
