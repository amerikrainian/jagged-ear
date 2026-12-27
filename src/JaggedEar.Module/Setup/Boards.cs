using JaggedEar.Core.Strings;

namespace JaggedEar.Module.Setup
{
    /// <summary>Island boards and their sides in words.</summary>
    internal static class Boards
    {
        /// <summary>A side the game writes "A2" as "A side 2"; a thematic board's is the board alone.</summary>
        public static string Side(string side)
        {
            int at = side.Length;
            while (at > 0 && char.IsDigit(side[at - 1])) at--;
            return at < side.Length ? Strings.F("board.side", side.Substring(0, at), side.Substring(at)) : Core.Speech.SpriteName(side);
        }
    }
}
