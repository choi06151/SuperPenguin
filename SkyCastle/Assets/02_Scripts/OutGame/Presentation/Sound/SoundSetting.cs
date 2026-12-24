using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>소리를 껐는지 기억한다. 고른 값은 다음 접속에도 남고, 화면이 바뀌어도 그대로다.</summary>
    public static class SoundSetting
    {
        private const string MutedKey = "sound_muted";

        public static bool IsMuted => PlayerPrefs.GetInt(MutedKey, 0) == 1;

        /// <summary>지난번에 고른 값대로 소리를 켜거나 끈다.</summary>
        public static void Restore() => AudioListener.volume = IsMuted ? 0 : 1;

        public static void SetMuted(bool isMuted)
        {
            PlayerPrefs.SetInt(MutedKey, isMuted ? 1 : 0);
            Restore();
        }
    }
}
