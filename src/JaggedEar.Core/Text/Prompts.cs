using System.Text.RegularExpressions;

namespace JaggedEar.Core.Text
{
    /// <summary>
    /// The game's hints without the mouse: "Click and drag {Presence} to a land to add it." is "Choose
    /// {Presence} to add to a land". Only instructions are touched, never rules text.
    /// </summary>
    public static class Prompts
    {
        private static readonly Regex Tags = new Regex("<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex Reveal = new Regex("^Click below to show the fear cards, then click ", RegexOptions.Compiled);
        private static readonly Regex Button = new Regex("^Click a button to choose ", RegexOptions.Compiled);
        private static readonly Regex Where = new Regex("^Click to choose ", RegexOptions.Compiled);
        private static readonly Regex Click = new Regex("\\bClick (?:and drag |or drag )?", RegexOptions.Compiled);
        private static readonly Regex ToLand = new Regex("^(Choose .+?) to a land to (add|move) it$", RegexOptions.Compiled);
        private static readonly Regex TrailingIt = new Regex(" it(?= \\(|$)", RegexOptions.Compiled);
        private static readonly Regex Spaces = new Regex("\\s+", RegexOptions.Compiled);

        public static string Short(string hint)
        {
            if (string.IsNullOrWhiteSpace(hint)) return null;
            string s = Spaces.Replace(Tags.Replace(hint, ""), " ").Trim();
            string source = "";
            int colon = s.IndexOf(": Click", System.StringComparison.Ordinal);
            if (colon > 0) { source = s.Substring(0, colon + 2); s = s.Substring(colon + 2); }
            s = Reveal.Replace(s, "Choose ");
            s = Button.Replace(s, "Choose ");
            s = Where.Replace(s, "Choose ");
            s = Click.Replace(s, "Choose ");
            s = s.TrimEnd('.');
            s = ToLand.Replace(s, "$1 to $2 to a land");
            s = TrailingIt.Replace(s, "");
            return source + s;
        }
    }
}
