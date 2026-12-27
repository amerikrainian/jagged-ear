using System;
using System.Collections.Generic;
using System.Linq;
using JaggedEar.Contracts;
using JaggedEar.Core.Graph;

namespace JaggedEar.Core.Settings
{
    /// <summary>One fact of a readout: its part, and its text read when it is spoken.</summary>
    public struct Fact
    {
        public string Part;
        public Func<string> Text;
        public bool Live;
        /// <summary>Whether the fact is a line of its own in the buffer, not part of the head line.</summary>
        public bool OwnLine;
        /// <summary>The same in fewer words, for a part that offers it, or null.</summary>
        public Func<string> Short;

        public Fact(string part, Func<string> text, bool live = false)
        {
            Part = part;
            Text = text;
            Live = live;
            OwnLine = false;
            Short = null;
        }
    }

    /// <summary>
    /// What the mod says of one kind of thing (a land, a power card), as named parts the player can
    /// silence, hide from the control buffer, and put in another order (Wildermouth's readouts). A part
    /// silenced is still in the buffer until hidden there too. Settings live in the host's store under
    /// "readouts.&lt;key&gt;.*", read at speak time; only what differs from the defaults is stored.
    /// </summary>
    public sealed class Readout
    {
        private readonly string[] _defaults;
        private readonly HashSet<string> _quiet;

        private HashSet<string> _shortens = new HashSet<string>();

        public string Key { get; }

        /// <summary>The parts, first to last as spoken by default; <paramref name="quiet"/> names those
        /// not spoken until the player turns them on.</summary>
        public Readout(string key, string[] parts, params string[] quiet)
        {
            Key = key;
            _defaults = parts;
            _quiet = new HashSet<string>(quiet);
        }

        /// <summary>The parts with a shorter wording to choose (their facts carry it).</summary>
        public Readout Shortens(params string[] parts)
        {
            _shortens = new HashSet<string>(parts);
            return this;
        }

        public bool CanShorten(string part) => _shortens.Contains(part);
        public bool IsShort(string part) => CanShorten(part) && (Store()?.GetBool(ShortKey(part), false) ?? false);
        public void SetShort(string part, bool on) => Store()?.SetBool(ShortKey(part), on);

        public static Func<ISettingsStore> Store = () => null;

        public string Label => Strings.Strings.Get("readout." + Key);
        public static string PartLabel(string part) => Strings.Strings.Get("part." + part);

        private string OrderKey => "readouts." + Key + ".order";
        private string SpeakKey(string part) => "readouts." + Key + "." + part + ".speak";
        private string ShortKey(string part) => "readouts." + Key + "." + part + ".short";
        private string BufferKey(string part) => "readouts." + Key + "." + part + ".buffer";

        public bool Speaks(string part) => Store()?.GetBool(SpeakKey(part), !_quiet.Contains(part)) ?? !_quiet.Contains(part);
        public void SetSpeaks(string part, bool on) => Store()?.SetBool(SpeakKey(part), on);
        public bool Buffers(string part) => Store()?.GetBool(BufferKey(part), true) ?? true;
        public void SetBuffers(string part, bool on) => Store()?.SetBool(BufferKey(part), on);

        /// <summary>The parts in the player's order; one added since that order was saved takes its place
        /// after its nearest earlier default neighbour.</summary>
        public IReadOnlyList<string> Order
        {
            get
            {
                string saved = Store()?.GetString(OrderKey, "");
                return string.IsNullOrEmpty(saved) ? _defaults : Merge(saved.Split(','), _defaults);
            }
        }

        public static List<string> Merge(IEnumerable<string> saved, IReadOnlyList<string> defaults)
        {
            var result = saved.Where(defaults.Contains).Distinct().ToList();
            for (int i = 0; i < defaults.Count; i++)
            {
                if (result.Contains(defaults[i])) continue;
                int at = 0;
                for (int j = i - 1; j >= 0 && at == 0; j--) at = result.IndexOf(defaults[j]) + 1;
                result.Insert(at, defaults[i]);
            }
            return result;
        }

        /// <summary>Move a part one place earlier (-1) or later (1); false at either end.</summary>
        public bool Move(string part, int by)
        {
            var order = Order.ToList();
            int at = order.IndexOf(part), to = at + by;
            if (at < 0 || to < 0 || to >= order.Count) return false;
            order.RemoveAt(at);
            order.Insert(to, part);
            Store()?.SetString(OrderKey, string.Join(",", order));
            return true;
        }

        public void Reset()
        {
            var store = Store();
            if (store == null) return;
            store.SetString(OrderKey, "");
            foreach (string part in _defaults)
            {
                store.SetBool(SpeakKey(part), !_quiet.Contains(part));
                store.SetBool(BufferKey(part), true);
                if (CanShorten(part)) store.SetBool(ShortKey(part), false);
            }
        }

        /// <summary>The facts as a node's announcements, in the player's order. The first of the spoken
        /// ones is its label for search.</summary>
        public List<NodeAnnouncement> Parts(IEnumerable<Fact> facts)
        {
            var byPart = new Dictionary<string, Fact>();
            foreach (var fact in facts) byPart[fact.Part] = fact;
            var list = new List<NodeAnnouncement>();
            foreach (string part in Order)
            {
                if (!byPart.TryGetValue(part, out var fact)) continue;
                var text = fact.Short != null && IsShort(part) ? fact.Short : fact.Text;
                list.Add(new NodeAnnouncement(text, fact.Live, Key + "." + part) { Spoken = Speaks(part), Buffered = Buffers(part), OwnLine = fact.OwnLine });
            }
            return list;
        }

        /// <summary>The spoken line of the facts.</summary>
        public string Line(IEnumerable<Fact> facts)
        {
            var said = Parts(facts).Where(p => p.Spoken).Select(p => p.Text()).Where(t => !string.IsNullOrEmpty(t));
            string line = Text.Phrase.Join(said);
            return line.Length > 0 ? line : null;
        }
    }
}
