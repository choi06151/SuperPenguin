namespace SkyCastle.Shared
{
    public interface IMomVoice
    {
        void Say(string text, MomFace face = MomFace.Normal, float seconds = 3);
    }
}
