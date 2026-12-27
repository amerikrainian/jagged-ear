using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace JaggedEar.Core.Text
{
    /// <summary>
    /// The digital rulebook's words for the ear. Its pages are laid out for the eye: an icon stands beside
    /// its own name ("Sun {Sun}"), bullets and hard line breaks shape the paragraphs. The rules themselves
    /// are not reworded.
    /// </summary>
    public static class RulebookText
    {
        private static readonly Regex Sprite = new Regex("<sprite\\s+name=\"?([^\">\\s]+)\"?[^>]*>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        // An icon struck through: another drawn over it.
        private static readonly Regex Struck = new Regex("(<sprite\\s+name=\"?[^\">\\s]+\"?[^>]*>)(?:</?(?:space|size|voffset)[^>]*>|\\s)*<sprite\\s+name=\"?Without\"?[^>]*>", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        // The same over a word: "INVADE{Without}RS".
        private static readonly Regex StruckWord = new Regex("([\\p{L}]+)(?:</?(?:space|size|voffset)[^>]*>)*<sprite\\s+name=\"?Without\"?[^>]*>([\\p{L}]*)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex Tags = new Regex("<[^<>]+>", RegexOptions.Compiled);
        private static readonly Regex Word = new Regex("[\\p{L}\\d'’]+", RegexOptions.Compiled);
        private static readonly Regex Item = new Regex("^\\s*(?:•|\\d+\\.)", RegexOptions.Compiled);
        private static readonly Regex Ended = new Regex("[.!?:;)\"”]$", RegexOptions.Compiled);

        /// <summary>One text in one line.</summary>
        public static string Line(string raw) => Tidy(Icon(raw).Replace('\n', ' '));

        /// <summary>One text by its paragraphs, a line broken in mid-sentence made whole.</summary>
        public static List<string> Lines(string raw)
        {
            var lines = new List<string>();
            foreach (string part in Icon(raw).Split('\n'))
            {
                string line = Tidy(part);
                if (line.Length == 0) continue;
                string last = lines.LastOrDefault();
                bool goesOn = last != null && !Item.IsMatch(part) && (char.IsLower(line[0]) || line[0] == '.' || (last.Length > 60 && !Ended.IsMatch(last)));
                if (goesOn) lines[lines.Count - 1] = last + (line[0] == '.' ? "" : " ") + line;
                else lines.Add(line);
            }
            return lines;
        }

        // Icons as words, but for one whose name is written beside it.
        private static string Icon(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            raw = StruckWord.Replace(Struck.Replace(raw.Replace("\r", ""), " no $1"), "no $1$2");
            string text = Sprite.Replace(raw, m => Echoes(raw, m) ? "" : m.Value);
            return Tags.Replace(Icons.Words(text), "");
        }

        private static bool Echoes(string raw, Match icon)
        {
            string name = Stems(Icons.Word(icon.Groups[1].Value));
            if (name.Length == 0) return false;
            string before = Tags.Replace(raw.Substring(0, icon.Index), ""), after = Tags.Replace(raw.Substring(icon.Index + icon.Length), "");
            // Counted, it is the word: "Gather 1 {Town}".
            if (Regex.IsMatch(before, "\\d\\s*$")) return false;
            int size = name.Split(' ').Length;
            var led = Word.Matches(before).Cast<Match>().Select(m => m.Value).ToList();
            string near = Stems(string.Join(" ", led.Skip(System.Math.Max(0, led.Count - 2 - size))));
            string next = Stems(string.Join(" ", Word.Matches(after).Cast<Match>().Select(m => m.Value).Take(size)));
            return next == name || (" " + near + " ").Contains(" " + name + " ");
        }

        private static string Stems(string words) => string.Join(" ", words.ToLowerInvariant().Split(' ').Where(w => w.Length > 0)
            .Select(w => w.EndsWith("ies") ? w.Substring(0, w.Length - 3) + "y" : w.EndsWith("s") && !w.EndsWith("ss") ? w.Substring(0, w.Length - 1) : w));

        private static string Tidy(string text)
        {
            text = text.Replace("•", " ").Replace('\u00a0', ' ').Replace('\t', ' ');
            text = Regex.Replace(text, "\\(\\s*\\)", "");
            text = Regex.Replace(text, "(?<=\\p{Ll}):(?=\\p{Lu})", ": ");       // "Ravage Step:The part"
            text = Regex.Replace(text, "^(\\s*\\d+)\\.(?=\\p{L})", "$1. ");       // "1.That"
            text = Regex.Replace(text, "\\s+(?=[,;]|\\.(?!\\.))", "");
            text = Regex.Replace(text, ",(?:\\s*,)+", ",");
            text = Regex.Replace(text, "(?<!\\.)\\.\\.(?!\\.)", ".");
            text = Regex.Replace(text, "\\ba (?=escalation\\b)", "an ");         // its icon, after "a"
            return Regex.Replace(text, "\\s+", " ").Trim();
        }
    }
}
