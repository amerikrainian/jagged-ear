using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core.Graph;
using JaggedEar.Core.UI;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Decisions
{
    /// <summary>One thing a decision offers: what it is about, what taking it does, and, for one whose
    /// amount or destination is set in place, how Left and Right change it.</summary>
    internal sealed class Choice
    {
        public string Id;
        /// <summary>The game's thing chosen: it gives the choice its readout, and its place on the map.</summary>
        public BaseController Subject;
        /// <summary>The words of a choice that is no one thing ("2 explorers, A5 wetland"), or null.</summary>
        public Func<string> Label;
        /// <summary>What stands with it now: "selected", "2 damage"; spoken when it changes.</summary>
        public Func<string> State;
        /// <summary>Whether the state is said ahead of all else: what is selected, among many that may be.</summary>
        public bool StateFirst;
        /// <summary>Whether Enter turns the state on or off, so that it is read back; so it is wherever Left
        /// and Right change it. Any other state only describes ("hand", "1 energy").</summary>
        public bool Toggles;
        public Func<IEnumerable<string>> Details;
        public Func<bool> Enabled;
        /// <summary>Whether it is only listed for what it is, not to be taken now: said ahead of its label.</summary>
        public bool Unavailable;
        public Action Take;
        public Action<int, bool> Adjust;
        public Action Clear;
        /// <summary>What else can be opened from it, or null: a power's thresholds.</summary>
        public Action Secondary;
        /// <summary>What was set there, or null.</summary>
        public Func<string> SecondaryState;
        /// <summary>What it shares with its neighbours in the list to stand beside them, Left and Right going
        /// between, or null for a line of its own.</summary>
        public string Row;
        /// <summary>The land it lies in, for the map: the subject itself, or where the piece stands.</summary>
        public IslandLocationController Land;

        public NodeVtable Node()
        {
            NodeVtable vt;
            var state = StateFirst ? null : State;
            if (Label != null)
                vt = new NodeVtable
                {
                    Announcements = new List<NodeAnnouncement>
                    {
                        new NodeAnnouncement(Label, kind: AnnouncementKinds.Label),
                        new NodeAnnouncement(state ?? (() => null), kind: AnnouncementKinds.Value),
                    },
                    SearchText = Label,
                };
            else vt = Nodes.Of(Subject, state);
            // Not of the "selected" kind, which would have Tab land on it rather than on the first choice.
            if (StateFirst && State != null)
                vt.Announcements = new[] { new NodeAnnouncement(State, kind: AnnouncementKinds.Value) }.Concat(vt.Announcements).ToList();
            if (Unavailable)
                vt.Announcements = new[] { new NodeAnnouncement(() => Core.Strings.Strings.Get("choice.unavailable"), kind: AnnouncementKinds.Value) }.Concat(vt.Announcements).ToList();
            if (Enabled != null)
                vt.Announcements = vt.Announcements.Concat(new[] { new NodeAnnouncement(() => Enabled() ? null : Core.Strings.Strings.StateDisabled, kind: AnnouncementKinds.Enabled) }).ToList();
            vt.Details = Details;
            if (Subject != null) vt.Subject = () => Subject;
            vt.OnActivate = Take == null ? (Action)null : () => { if (Enabled == null || Enabled()) Take(); };
            if (Unavailable) vt.OnActivate = () => Core.Speech.Say(Core.Strings.Strings.Get("growth.unusable"), interrupt: true);
            vt.OnAdjust = Adjust;
            vt.OnSecondary = Clear == null ? Secondary : () => { Clear(); Core.Speech.Say(vt.StateText?.Invoke(), interrupt: true); };
            vt.StateText = Unavailable || State == null || (Adjust == null && !Toggles) ? null : Adjust == null ? State : () => { string now = State(); return string.IsNullOrEmpty(now) ? Core.Strings.Strings.Get("choice.none") : now; };
            return vt;
        }

        public static Choice Of(BaseController subject, Action take, Func<string> state = null) => new Choice
        {
            Id = subject.Identifier,
            Subject = subject,
            Take = take,
            State = state,
            Land = subject as IslandLocationController ?? (subject as PieceController)?.NativeOwnerIslandLocation,
        };

        /// <summary>One the tutorial keeps the player from. No land given: the map marks where something can
        /// be chosen.</summary>
        public static Choice Blocked(BaseController subject, Func<string> state = null) => new Choice
        {
            Id = subject.Identifier, Subject = subject, State = state, Unavailable = true,
        };

        public static Choice Button(string id, Func<string> label, Action take, Func<bool> enabled = null) => new Choice
        {
            Id = id, Label = label, Take = take, Enabled = enabled,
        };
    }
}
