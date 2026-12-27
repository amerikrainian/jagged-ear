using System;
using System.Collections.Generic;
using JaggedEar.Contracts;

namespace JaggedEar.Core.Events
{
    /// <summary>The settings' groups of event kinds, in the order the settings list them.</summary>
    public enum EventGroup
    {
        Turn,
        Invaders,
        Spirits,
        Island,
        Other,
    }

    /// <summary>
    /// One kind of game event the mod reports ("Growth", "Blight"), with its settings: whether it is
    /// spoken and whether it goes to the log. They live in the host's store under "events.&lt;key&gt;.*",
    /// read live on every event.
    /// </summary>
    public sealed class EventKind
    {
        public string Key { get; }
        public EventGroup Group { get; }
        public bool AnnounceDefault { get; }

        public EventKind(string key, EventGroup group, bool announce = true)
        {
            Key = key;
            Group = group;
            AnnounceDefault = announce;
        }

        /// <summary>The kind's name in the settings.</summary>
        public string Label => Strings.Strings.Get("event_kind." + Key);

        public string AnnounceKey => "events." + Key + ".announce";
        public string BufferKey => "events." + Key + ".buffer";

        public bool Announces(ISettingsStore store) => store == null ? AnnounceDefault : store.GetBool(AnnounceKey, AnnounceDefault);
        public bool Buffers(ISettingsStore store) => store == null || store.GetBool(BufferKey, true);
    }

    /// <summary>Every event kind the mod reports, in the order the settings list them.</summary>
    public static class EventKinds
    {
        private static readonly List<EventKind> _all = new List<EventKind>();
        public static IReadOnlyList<EventKind> All => _all;

        private static EventKind K(string key, EventGroup group)
        {
            var kind = new EventKind(key, group);
            _all.Add(kind);
            return kind;
        }

        public static readonly EventKind Phase = K("phase", EventGroup.Turn);
        public static readonly EventKind Invaders = K("invaders", EventGroup.Invaders);
        public static readonly EventKind Fear = K("fear", EventGroup.Invaders);
        public static readonly EventKind EventCard = K("event_card", EventGroup.Invaders);
        public static readonly EventKind Power = K("power", EventGroup.Spirits);
        public static readonly EventKind Growth = K("growth", EventGroup.Spirits);
        public static readonly EventKind Cards = K("cards", EventGroup.Spirits);
        public static readonly EventKind Energy = K("energy", EventGroup.Spirits);
        public static readonly EventKind Presence = K("presence", EventGroup.Spirits);
        public static readonly EventKind Pieces = K("pieces", EventGroup.Island);
        public static readonly EventKind Damage = K("damage", EventGroup.Island);
        public static readonly EventKind Blight = K("blight", EventGroup.Island);
        public static readonly EventKind Rule = K("rule", EventGroup.Other);
        public static readonly EventKind Message = K("message", EventGroup.Other);
    }
}
