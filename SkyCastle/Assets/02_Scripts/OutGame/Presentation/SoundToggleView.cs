using UnityEngine;
using UnityEngine.UI;

namespace SkyCastle.Presentation
{
    /// <summary>소리를 켜고 끄는 버튼. 고른 값은 다음 접속에도 남는다.</summary>
    public sealed class SoundToggleView : MonoBehaviour
    {
        private const string MutedKey = "sound_muted";

        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private Sprite _on;
        [SerializeField] private Sprite _off;

        private void Awake()
        {
            _button.onClick.AddListener(() => Apply(AudioListener.volume > 0));
            Apply(PlayerPrefs.GetInt(MutedKey, 0) == 1);
        }

        private void Apply(bool muted)
        {
            AudioListener.volume = muted ? 0 : 1;
            _icon.sprite = muted ? _off : _on;
            PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
        }
    }
}
