using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    public sealed class MockExamPopup : MonoBehaviour
    {
        [SerializeField] private Text _label;

        public async Awaitable PlayAsync()
        {
            gameObject.SetActive(true);
            _label.text = "모의고사 푸는 중";
            for (var i = 0; i < 3; i++)
            {
                await Awaitable.WaitForSecondsAsync(0.8f);
                _label.text += ".";
            }

            gameObject.SetActive(false);
        }
    }
}
