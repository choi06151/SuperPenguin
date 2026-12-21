using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.InGame
{
    public sealed class ComboCounter : MonoBehaviour
    {
        private const float Duration = 2;

        [SerializeField] private Text _text;

        private float _timer;

        public int Count { get; private set; }

        public void Add()
        {
            Count++;
            _timer = Duration;
        }

        public void Break() => Count = 0;

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0)
            {
                Count = 0;
            }

            _text.text = Count >= 3 ? Count + " 콤보!" : string.Empty;
        }
    }
}
