using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace JaggedEar.Core.Text
{
    /// <summary>
    /// The game's inline icons as words. Its texts carry them as tokens ("Gather 1 {Dahan}.") until they
    /// are drawn, then as sprites (<c>&lt;sprite name="Dahan"&gt;</c>); either reads the same here. A piece
    /// after a number other than one is read in the plural, since the drawn icon has none.
    /// </summary>
    public static class Icons
    {
        private static readonly Dictionary<string, string> Named = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "SacredSite", "sacred site" },
            { "Beast", "beasts" },
            { "MarkedBeast", "marked beasts" },
            { "Badland", "badlands" },
            { "Wild", "wilds" },
            { "DestroyedPresenceNew", "destroyed presence" },
            { "DestroyedPresence", "destroyed presence" },
            { "Any", "any element" },
            { "Minor", "minor power" },
            { "Major", "major power" },
            { "ImpendingEnergy", "impending energy" },
            { "CurvedArrow", "move" },
            { "NoBlight", "no blight" },
            { "RangeArrow", "range" },
            { "SquiggleLeft", "" },
            { "SquiggleRight", "" },
            { "Without", "" },
        };

        private static readonly HashSet<string> Plurals = new HashSet<string> { "explorer", "town", "city", "sacred site" };

        private static readonly Regex Token = new Regex("\\{([^{}\\s]+)\\}|<sprite\\s+name=\"?([^\">\\s]+)\"?[^>]*>(?:<space=[^>]*>(?:<voffset=[^>]*>)?(\\d+)(?:</voffset>)?)?",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex Range = new Regex("^(\\+?\\d+)Range$", RegexOptions.Compiled);
        private static readonly Regex Numbered = new Regex("^(.*?)-?(\\d+)$", RegexOptions.Compiled);
        private static readonly Regex Layout = new Regex("<(?:space|indent|voffset|line-height|size|pos|width)=?[^>]*>|</(?:indent|voffset|line-height|size|width)>",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex NumberBefore = new Regex("(\\d+)\\s*$", RegexOptions.Compiled);

        public static string Words(string text)
        {
            if (string.IsNullOrEmpty(text) || (text.IndexOf('{') < 0 && text.IndexOf('<') < 0)) return text;
            var sb = new StringBuilder(text.Length + 16);
            int at = 0;
            bool many = false; // whether the last icon stood after a number: "3 {Explorer}/{Town}" counts both
            foreach (Match m in Token.Matches(text))
            {
                bool alike = many && m.Index - at == 1 && text[at] == '/';
                sb.Append(text, at, m.Index - at);
                at = m.Index + m.Length;
                string name = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                if (m.Groups[3].Success) name += m.Groups[3].Value;
                string word = Word(name);
                if (word == "\n") { sb.Append(word); continue; }
                if (word.Length == 0) continue;
                var before = NumberBefore.Match(Layout.Replace(sb.ToString(), ""));
                many = alike || (before.Success && before.Groups[1].Value != "1");
                if (many) word = Plural(word);
                if (sb.Length > 0 && NeedsSpace(sb[sb.Length - 1])) sb.Append(' ');
                sb.Append(word);
                if (at < text.Length && (char.IsLetterOrDigit(text[at]) || text[at] == '{' || StartsSprite(text, at))) sb.Append(' ');
            }
            sb.Append(text, at, text.Length - at);
            return Layout.Replace(sb.ToString(), "");
        }

        private static bool StartsSprite(string text, int at) => string.CompareOrdinal(text, at, "<sprite", 0, 7) == 0;

        private static bool NeedsSpace(char c) => char.IsLetterOrDigit(c) || c == ')' || c == '.' || c == ',' || c == ':';

        private static string Plural(string word)
        {
            if (!Plurals.Contains(word)) return word;
            return word == "city" ? "cities" : word + "s";
        }

        /// <summary>One icon's word: "Presence" -> "presence", "+1Range" -> "+1 range", "RangeArrow2" ->
        /// "range 2", "EnergyCost3" -> "3 energy".</summary>
        public static string Word(string name)
        {
            string lower = name.ToLowerInvariant();
            if (lower == "br") return "\n";
            if (lower == "or") return "or";
            if (lower.StartsWith("bullet", StringComparison.Ordinal) || lower == "endbullet") return "";
            if (Named.TryGetValue(name, out var word)) return word;
            var range = Range.Match(name);
            if (range.Success) return range.Groups[1].Value + " range";
            var numbered = Numbered.Match(name);
            if (numbered.Success && numbered.Groups[1].Length > 0)
            {
                string of = numbered.Groups[1].Value, number = numbered.Groups[2].Value;
                if (of == "EnergyCost") return number + " energy";
                string base_ = Word(of);
                return of == "RangeArrow" ? base_ + " " + number : number + " " + (number == "1" ? base_ : Plural(base_));
            }
            string split = Speech.SpriteName(name).ToLowerInvariant();
            // Two terrains drawn as one icon: "SandsWetland" is a land of either.
            var parts = split.Split(' ');
            return parts.Length == 2 && Array.IndexOf(Terrains, parts[0]) >= 0 && Array.IndexOf(Terrains, parts[1]) >= 0 ? parts[0] + " or " + parts[1] : split;
        }

        private static readonly string[] Terrains = { "jungle", "mountain", "sands", "wetland", "ocean" };
    }
}
