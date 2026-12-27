using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Decisions;
using JaggedEar.Module.Interop;
using JaggedEar.Module.Table;
using JaggedEar.Module.UI;

namespace JaggedEar.Module.Screens.Game
{
    /// <summary>Which spirit's cards and panel are in hand, with several at the table.</summary>
    internal static class Seat
    {
        private static string _chosen;

        public static SpiritController Spirit
        {
            get
            {
                var all = Live.Spirits.ToList();
                return all.FirstOrDefault(s => s.Identifier == _chosen) ?? all.FirstOrDefault();
            }
        }

        public static void Take(SpiritController spirit) => _chosen = spirit.Identifier;

        public static void Turn(int step)
        {
            var all = Live.Spirits.ToList();
            if (all.Count < 2) return;
            Take(all[(all.IndexOf(Spirit) + step + all.Count) % all.Count]);
            Core.Speech.Say(Table.Readouts.Spirit.Line(Spirits.Facts(Spirit)), interrupt: true);
        }

        public static string Named(string key) => Live.Spirits.Count() > 1 ? Strings.F("spirit.of", Strings.Get(key), Spirit?.ShortTitle) : Strings.Get(key);
    }

    /// <summary>The spirit's cards: hand, in play, discard, each a section laid out left to right. A card that can be played or
    /// used now is, by Enter, as from the decision's own list.</summary>
    internal sealed class CardsSection : ScreenSection
    {
        public const string Stop = "cards";

        public override void Build(GraphBuilder b)
        {
            var spirit = Seat.Spirit;
            if (spirit == null) return;
            b.BeginStop(Stop).PushContext(Seat.Named("game.cards"), positions: false);
            Pile(b, "cards.hand", spirit.Hand);
            Pile(b, "cards.in_play", spirit.PlayArea);
            Pile(b, "cards.discard", spirit.Discard);
            if (spirit.SpecialRuleLocation != null && spirit.SpecialRuleLocation.CardControllers.Any()) Pile(b, "cards.set_aside", spirit.SpecialRuleLocation);
            if (spirit.IsCurrentlyUsingPowerProgression) Pile(b, "cards.progression", spirit.PowerProgressionDeck);
            b.PopContext();
        }

        public static void Pile(GraphBuilder b, string name, LocationController place, bool live = true)
        {
            var cards = place?.CardControllers.ToList() ?? new List<CardController>();
            b.SetRegion(name).PushContext(Strings.F("cards.pile", Strings.Get(name), cards.Count));
            b.StartRow(edges: true);
            if (cards.Count == 0) b.AddItem(ControlId.Structural(name + ":none"), GameNodes.Text(() => Strings.Get("cards.none")));
            foreach (var card in cards) b.AddItem(ControlId.Structural(name + ":" + card.Identifier + card.InstanceIdentifier), live ? Thing(card) : Nodes.Of(card));
            b.EndRow().PopContext();
        }

        /// <summary>A card or power, with what can be done with it now on Enter.</summary>
        internal static NodeVtable Thing(BaseController thing)
        {
            Func<Choice> choice = () => Open.All().Where(d => !(d is ContinueDecision)).SelectMany(d => d.Choices())
                .FirstOrDefault(c => !c.Unavailable && (c.Subject == thing || (thing is PowerCardController card && c.Subject == card.PowerController)));
            var vt = Nodes.Of(thing, () =>
            {
                var c = choice();
                if (c == null) return null;
                string set = c.SecondaryState?.Invoke();
                return set == null ? Strings.Get("cards.usable") : Strings.Get("cards.usable") + ", " + set;
            });
            vt.OnActivate = () =>
            {
                var c = choice();
                if (c != null) c.Take();
                else Core.Speech.Say(Strings.Get("cards.not_now"), interrupt: true);
            };
            var power = thing as PowerController ?? (thing as PowerCardController)?.PowerController;
            if (power?.PowerElementOptionControllers?.Any() == true)
                vt.OnSecondary = () =>
                {
                    var c = choice();
                    if (c?.Secondary != null) c.Secondary();
                    else Core.Speech.Say(Strings.Get(c == null ? "cards.not_now" : "power.no_skip"), interrupt: true);
                };
            return vt;
        }
    }

    /// <summary>The spirit's panel: its numbers, innate powers, special rules, growth and presence tracks,
    /// each track laid out left to right.</summary>
    internal sealed class SpiritSection : ScreenSection
    {
        public const string Stop = "spirit";

        public override void Build(GraphBuilder b)
        {
            if (Seat.Spirit != null) Sheet(b, Seat.Spirit);
        }

        /// <summary>A spirit's panel, at the table or before a game: <paramref name="live"/> powers are there to use.</summary>
        public static void Sheet(GraphBuilder b, SpiritController s, bool live = true)
        {
            b.BeginStop(Stop).PushContext(s.TitleWithAspect, positions: false);
            b.SetRegion("status");
            Line(b, "energy", () => Spirits.Energy(s));
            Line(b, "plays", () => Spirits.Plays(s));
            Line(b, "elements", () => Spirits.ElementLine(s));
            Section(b, "spirit.innate", s.InnatePowerControllers.Select(p => new KeyValuePair<string, NodeVtable>(p.Identifier, live ? CardsSection.Thing(p) : Nodes.Of(p))));
            Section(b, "spirit.rules", s.SpecialRuleControllers.Where(r => r.SpecialRule.Title != null).Select(r => new KeyValuePair<string, NodeVtable>(r.Identifier, Rule(r))));
            Section(b, "spirit.growth", s.AllGrowthGroupControllers.Select(g => new KeyValuePair<string, NodeVtable>(g.Identifier, Growth(g))));
            foreach (var track in s.PresenceTrackNodeControllers.GroupBy(Spirits.Track))
                Section(b, "track." + track.Key + ".title", track.Select(n => new KeyValuePair<string, NodeVtable>(n.Identifier, Space(n))), row: true);
            b.PopContext();
        }

        private static void Line(GraphBuilder b, string id, Func<string> text)
            => b.AddItem(ControlId.Structural("spirit:" + id), new NodeVtable { Announcements = new[] { new NodeAnnouncement(text, live: true, kind: AnnouncementKinds.Label) } });

        private static void Section(GraphBuilder b, string name, IEnumerable<KeyValuePair<string, NodeVtable>> rows, bool row = false)
        {
            var list = rows.ToList();
            if (list.Count == 0) return;
            b.SetRegion(name).PushContext(Strings.Get(name));
            if (row) b.StartRow(edges: true);
            foreach (var item in list) b.AddItem(ControlId.Structural(name + ":" + item.Key), item.Value);
            if (row) b.EndRow();
            b.PopContext();
        }

        private static NodeVtable Rule(SpecialRuleController rule)
        {
            var vt = GameNodes.Text(() => rule.Title);
            var parts = vt.Announcements.ToList();
            parts.Add(new NodeAnnouncement(() => Cards.Join(rule.SpecialRule.Body), kind: AnnouncementKinds.Tooltip));
            vt.Announcements = parts;
            return vt;
        }

        private static NodeVtable Growth(GrowthGroupController group)
        {
            var vt = GameNodes.Text(() => Spirits.Growth(group));
            var parts = vt.Announcements.ToList();
            parts.Add(new NodeAnnouncement(() => Spirits.GrowthState(group), kind: AnnouncementKinds.Value));
            vt.Announcements = parts;
            return vt;
        }

        private static NodeVtable Space(PresenceTrackNodeController node)
        {
            var vt = GameNodes.Text(() => Spirits.Space(node));
            var parts = vt.Announcements.ToList();
            parts.Add(new NodeAnnouncement(() => Strings.Get(node.IsCovered ? "track.covered" : "track.open"), kind: AnnouncementKinds.Value));
            vt.Announcements = parts;
            return vt;
        }
    }

    /// <summary>The other side of the table: the invader cards by what they do next, fear, the blight
    /// card, the event, the adversary and scenario.</summary>
    internal sealed class InvaderSection : ScreenSection
    {
        public const string Stop = "invaders";

        public override void Build(GraphBuilder b)
        {
            var gc = Live.Gc;
            if (gc == null) return;
            b.BeginStop(Stop).PushContext(Strings.Get("game.invaders"), positions: false);
            b.SetRegion("cards");
            foreach (var slot in Invaders.Coming(gc)) Slot(b, slot);
            Row(b, "explore", () => Invaders.Explore(gc), null);
            b.SetRegion("fear");
            Row(b, "fear", () => Invaders.Fear(gc), () => Invaders.FearDetails(gc));
            Row(b, "terror", () => string.Join(", ", new[] { Invaders.Terror(gc), gc.TerrorLevel > 3 || gc.TerrorLevelCardController == null ? null : Cards.Victory(gc.TerrorLevelCardController) }.Where(t => !string.IsNullOrEmpty(t))), null);
            foreach (var card in gc.FearEarned.CardControllers) Card(b, "earned", card);
            b.SetRegion("blight");
            Row(b, "blight", () => Invaders.Blight(gc), () => new[] { Cards.Body(gc.BlightCardController) });
            b.SetRegion("others");
            foreach (var card in gc.PlayArea.CardControllers) Card(b, "play", card);
            foreach (var adversary in gc.AdversaryControllers ?? Enumerable.Empty<AdversaryController>()) Card(b, "adversary", adversary, () => Strings.F("adversary.at", adversary.Level ?? 0));
            if (gc.ScenarioController != null) Card(b, "scenario", gc.ScenarioController);
            Row(b, "discard", () => Strings.F("invaders.discard", string.Join(", ", gc.DiscardSlot.CardControllers.Select(Cards.Title))), null, gc.DiscardSlot.CardControllers.Any());
            b.SetRegion("decks");
            Pile(b, "minor", gc.MinorPowerDeck, gc.MinorPowerDiscard);
            Pile(b, "major", gc.MajorPowerDeck, gc.MajorPowerDiscard);
            if (gc.FearDiscard != null) Pile(b, "fear", null, gc.FearDiscard);
            if (gc.IsUsingEvents) Pile(b, "event", gc.EventDeck, gc.EventDiscard);
            foreach (var effect in gc.StatusEffectControllers.Where(e => !e.SuppressDisplayText && !string.IsNullOrEmpty(e.DisplayText) && (e.IslandLocations == null || !e.IslandLocations.Any())))
            {
                var e = effect;
                Row(b, "effect:" + e.Identifier, () => e.DisplayText, null);
            }
            b.PopContext();
        }

        private static void Slot(GraphBuilder b, LocationController slot)
        {
            Row(b, slot.Identifier, () => Invaders.Slot(slot), () => slot.CardControllers.Select(Cards.Body));
        }

        // A deck by its count, its discards by name, each to read.
        private static void Pile(GraphBuilder b, string key, LocationController deck, LocationController discard)
        {
            var cards = discard.CardControllers.ToList();
            Row(b, "pile:" + key, () => (deck != null ? Strings.F("deck." + key, deck.NumberOfCards) + ", " : "") + Strings.F("deck." + key + ".discard", cards.Count), null, deck != null || cards.Count > 0);
            foreach (var card in cards) Card(b, "discard:" + key, card);
        }

        private static void Row(GraphBuilder b, string id, Func<string> text, Func<IEnumerable<string>> details, bool shown = true)
        {
            if (!shown) return;
            var vt = GameNodes.Text(text);
            vt.Details = details;
            b.AddItem(ControlId.Structural("invaders:" + id), vt);
        }

        private static void Card(GraphBuilder b, string where, CardController card, Func<string> state = null)
        {
            string id = "invaders:" + where + ":" + card.Identifier + card.InstanceIdentifier;
            var levels = card is FearCardController ? Cards.Body(card)?.Split('\n') : null;
            if (levels == null || !Table.Readouts.Card.Speaks("effect")) { b.AddItem(ControlId.Structural(id), Nodes.Of(card, state)); return; }
            // A fear card known: what it does at each terror level, a line each under its name.
            b.PushContext(Cards.Title(card), positions: false);
            for (int i = 0; i < levels.Length; i++)
            {
                string level = levels[i];
                b.AddItem(ControlId.Structural(id + ":" + i), GameNodes.Text(() => level));
            }
            b.PopContext();
        }
    }

    /// <summary>The spirits at the table, with several: Enter takes one's cards and panel in hand.</summary>
    internal sealed class SpiritsSection : ScreenSection
    {
        public const string Stop = "spirits";

        public override void Build(GraphBuilder b)
        {
            var all = Live.Spirits.ToList();
            if (all.Count < 2) return;
            b.BeginStop(Stop).PushContext(Strings.Get("game.spirits"));
            foreach (var spirit in all)
            {
                var s = spirit;
                var vt = Nodes.Of(s, () => s == Seat.Spirit ? Strings.StateSelected : null);
                vt.OnActivate = () => { Seat.Take(s); Core.Speech.Say(Strings.F("spirit.taken", s.ShortTitle), interrupt: true); };
                b.AddItem(ControlId.Structural("seat:" + s.Identifier), vt);
            }
            b.PopContext();
        }
    }
}
