using SkyCastle.Domain;

namespace SkyCastle.Presentation
{
    /// <summary>처음 하는 플레이어에게 무엇을 누르면 되는지 알려 주는 말.</summary>
    internal static class LaunchHint
    {
        public const string First = "발사를 눌러 펭귄을 보내자!";

        /// <summary>한 번이라도 날려 봤으면 안내하지 않는다.</summary>
        public static string For(Player player) => player.Intel > 0 ? "" : First;
    }
}
