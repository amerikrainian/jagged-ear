using System.Collections.Generic;
using System.Text;

namespace JaggedEar.Core.Text
{
    /// <summary>Parts said one after another: a comma between them, unless a part closes itself.</summary>
    public static class Phrase
    {
        public static StringBuilder Next(this StringBuilder sb)
        {
            if (sb.Length == 0) return sb;
            char last = sb[sb.Length - 1];
            return sb.Append(last == '.' || last == '!' || last == '?' || last == ':' ? " " : ", ");
        }

        public static string Join(IEnumerable<string> parts)
        {
            var sb = new StringBuilder();
            foreach (string part in parts) sb.Next().Append(part);
            return sb.ToString();
        }
    }
}
