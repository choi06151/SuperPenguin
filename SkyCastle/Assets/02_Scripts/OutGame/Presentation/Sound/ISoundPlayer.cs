namespace SkyCastle.Presentation
{
    /// <summary>효과음을 내는 곳. 부르는 쪽은 어떤 소리 파일인지 모른다.</summary>
    public interface ISoundPlayer
    {
        /// <summary>효과음을 낸다. 같은 소리가 한순간에 겹치면 한 번만 낸다.</summary>
        void Play(SoundId id, float pitch = 1);
    }
}
