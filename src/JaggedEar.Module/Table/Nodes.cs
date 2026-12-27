using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Settings;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;

namespace JaggedEar.Module.Table
{
    /// <summary>The node of any of the game's things, by what it is: one place says what a land or a card
    /// reads as, wherever it turns up.</summary>
    internal static class Nodes
    {
        public static NodeVtable Of(BaseController thing, Func<string> state = null)
        {
            switch (thing)
            {
                case IslandLocationController land: return From(Readouts.Land, () => Lands.Facts(land, state), thing);
                case PowerCardController card: return From(Readouts.Power, () => Cards.Power(card, state), thing);
                case PowerController power when power.OwnerPowerCardController != null: return From(Readouts.Power, () => Cards.Power(power.OwnerPowerCardController, state), thing);
                case PowerController power: return From(Readouts.Innate, () => Cards.Innate(power, state), thing);
                case CardController card: return From(Readouts.Card, () => Cards.Other(card, state), thing);
                case SpiritController spirit: return From(Readouts.Spirit, () => Spirits.Facts(spirit, state), thing);
                case PresenceTrackNodeController space: return Plain(() => Strings.F("track.from", Strings.Get("track." + Spirits.Track(space)), Spirits.Space(space)), state, thing);
                case PieceController piece: return Plain(() => Pieces.Name(piece), state, thing);
                default: return Plain(() => Spirits.Flat(thing.Title), state, thing);
            }
        }

        public static NodeVtable From(Readout readout, Func<List<Fact>> facts, BaseController subject = null)
        {
            List<Fact> made = null;
            Func<List<Fact>> once = () => made ?? (made = facts());
            return new NodeVtable
            {
                Announcements = new LazyParts(() => readout.Parts(once())),
                SearchText = () => once()[0].Text(),
                Subject = subject == null ? (Func<object>)null : () => subject,
            };
        }

        private static NodeVtable Plain(Func<string> label, Func<string> state, BaseController subject) => new NodeVtable
        {
            Announcements = new List<NodeAnnouncement>
            {
                new NodeAnnouncement(label, kind: AnnouncementKinds.Label),
                new NodeAnnouncement(state ?? (() => null), kind: AnnouncementKinds.Value),
            },
            SearchText = label,
            Subject = () => subject,
        };

        /// <summary>The label a thing is known by, in a line about something else.</summary>
        public static string Name(BaseController thing)
        {
            switch (thing)
            {
                case IslandLocationController land: return Lands.Name(land);
                case CardController card: return Cards.Title(card);
                case PieceController piece: return Pieces.Name(piece);
                case PresenceTrackNodeController space: return Spirits.Space(space);
                default: return Spirits.Flat(thing?.Title);
            }
        }
    }
}
