using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>소리를 켜고 끄는 버튼. 고른 값은 다음 접속에도 남는다.</summary>
    public sealed class SoundToggleView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private Sprite _on;
        [SerializeField] private Sprite _off;

        private void Awake()
        {
            _button.onClick.AddListener(Toggle);
            SoundSetting.Restore();
            ShowIcon();
        }

        private void Toggle()
        {
            SoundSetting.SetMuted(!SoundSetting.IsMuted);
            ShowIcon();
        }

        private void ShowIcon() => _icon.sprite = SoundSetting.IsMuted ? _off : _on;
    }
}
