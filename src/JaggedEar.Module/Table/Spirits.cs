using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core.Settings;
using JaggedEar.Core.Strings;

namespace JaggedEar.Module.Table
{
    /// <summary>A spirit's panel in words: its energy, elements, growth and presence tracks.</summary>
    internal static class Spirits
    {
        public static string Energy(SpiritController s) => Strings.F("spirit.energy", s.Energy, s.GetEnergyPerTurn());

        public static string Plays(SpiritController s) => Strings.F("spirit.plays", s.RemainingCardPlays, s.GetCardPlaysPerTurn());

        public static string ElementLine(SpiritController s)
        {
            string have = Cards.Elements(s.GetElements(null));
            string prepared = Cards.Elements(s.ElementMarkers);
            string markers = prepared != null ? Strings.F("spirit.markers", prepared) : null;
            return Strings.F("spirit.elements", have ?? Strings.Get("spirit.no_elements")) + (markers != null ? ". " + markers : "");
        }

        /// <summary>A spirit by itself, for a list of them.</summary>
        public static List<Fact> Facts(SpiritController s, Func<string> state = null) => new List<Fact>
        {
            new Fact("name", () => s.TitleWithAspect),
            new Fact("state", state ?? (() => null)),
            new Fact("energy", () => Energy(s)) { Short = () => Strings.F("cost.energy", s.Energy) },
            new Fact("plays", () => Plays(s)) { Short = () => Strings.F("spirit.plays_left", s.RemainingCardPlays) },
            new Fact("elements", () => ElementLine(s)),
            new Fact("lands", () => string.Join(", ", s.IslandLocationsWithPresence.Distinct().Select(Lands.Name))),
        };

        // ---- growth ----

        public static string Growth(GrowthOptionController option)
        {
            string title = Flat(option.Title);
            if (option.GrowthRange.HasValue && option.GrowthRange >= 0 && title.IndexOf("Presence", StringComparison.Ordinal) >= 0) title += ", " + Strings.F("power.range", option.GrowthRange);
            int? cost = option.GetEnergyCost();
            return cost > 0 ? title + ", " + Strings.F("cost.energy", cost) : title;
        }

        /// <summary>A growth group: its options in order.</summary>
        public static string Growth(GrowthGroupController group)
        {
            string text = string.Join("; ", group.GrowthOptionControllers.Select(Growth));
            return group.EnergyCost > 0 ? Strings.F("cost.energy", group.EnergyCost) + ": " + text : text;
        }

        public static string GrowthState(GrowthGroupController group)
            => group.HasBeenUsedThisTurn ? Strings.Get("growth.used") : group.HasLocking && group.IsUnlocked == false ? Strings.Get("growth.locked")
                : !group.IsGrowthGroupUsable ? Strings.Get("growth.unusable") : null;

        // ---- presence tracks ----

        /// <summary>What a track's space gives once its presence is gone, worded as the game's label.</summary>
        public static string Space(PresenceTrackNodeController node)
        {
            string elements = Cards.Elements(node.ElementTypes) ?? Strings.Get("element.any");
            if (node.IncludeAnyElement && node.ElementTypes != null && node.ElementTypes.Any()) elements += ", " + Strings.Get("element.any");
            if (node.ElementChoiceRequired) elements = elements.Replace(", ", " or ");
            string energy = Strings.F("track.energy_value", node.AmountOfEnergyPerTurn ?? node.Number);
            int? perTurn = node.AmountOfCardPlaysPerTurn ?? node.Number;
            string plays = perTurn == 1 ? Strings.Get("track.plays_one") : Strings.F("track.plays_value", perTurn);
            string reclaim = Strings.Get("track.reclaim");
            string growth = node.GrowthOptionController != null ? Flat(node.GrowthOptionController.Title) : null;
            string text;
            switch (node.TrackNodeType)
            {
                case TrackNodeType.EnergyPerTurn: text = energy; break;
                case TrackNodeType.CardPlaysPerTurn: text = plays; break;
                case TrackNodeType.Element: text = elements; break;
                case TrackNodeType.ReclaimCards: text = reclaim; break;
                case TrackNodeType.CardPlaysPerTurnAndReclaimOne: text = plays + ", " + reclaim; break;
                case TrackNodeType.CardPlaysPerTurnAndElement: text = plays + ", " + elements; break;
                case TrackNodeType.EnergyPerTurnAndElement: text = energy + ", " + elements; break;
                case TrackNodeType.EnergyPerTurnAndGrowthOption: text = energy + ", " + growth; break;
                case TrackNodeType.PlusCardPlaysPerTurn: text = Strings.F("track.plus_plays", node.Number); break;
                case TrackNodeType.ElementAndReclaimOne: text = elements + ", " + reclaim; break;
                case TrackNodeType.PayEnergyToGainPowerCard: text = Strings.F("track.pay_for_card", node.Number); break;
                case TrackNodeType.EnergyPerTurnAndReclaimOne: text = energy + ", " + reclaim; break;
                case TrackNodeType.GrowthOption: text = growth; break;
                case TrackNodeType.GrowthOptionAndElement: text = growth + ", " + elements; break;
                case TrackNodeType.PlusEnergyPerTurn: text = Strings.F("track.plus_energy", node.Number); break;
                case TrackNodeType.PlusEnergyPerTurnAndGrowthOption: text = Strings.F("track.plus_energy", node.Number) + ", " + growth; break;
                case TrackNodeType.PlusEnergyPerTurnAndElement: text = Strings.F("track.plus_energy", node.Number) + ", " + elements; break;
                case TrackNodeType.PermanentElement: text = node.AnyElementSelected.HasValue ? Cards.Elements(new[] { node.AnyElementSelected.Value }) : Strings.Get("track.permanent"); break;
                case TrackNodeType.EnergyPerTurnAndImpendingEnergyPerTurn: text = energy + ", " + Strings.F("track.impending_energy", node.Number); break;
                case TrackNodeType.ImpendingEnergyPerTurn: text = Strings.F("track.impending_energy", node.Number); break;
                case TrackNodeType.PlusImpendingCardPlaysPerTurn: text = Strings.F("track.impending_plays", node.Number); break;
                default: text = Strings.Get("track.nothing"); break;
            }
            if (node.GainEnergyOnce.HasValue) text += ", " + Strings.F("track.once", node.GainEnergyOnce);
            return text;
        }

        /// <summary>The track a space is on ("energy", "card plays"), from its identifier: the rules name
        /// a track no other way.</summary>
        public static string Track(PresenceTrackNodeController node)
        {
            string id = node.Identifier.Substring(node.OwnerSpiritController.Spirit.Identifier.Length <= node.Identifier.Length ? node.OwnerSpiritController.Spirit.Identifier.Length : 0);
            if (id.StartsWith("Energy", StringComparison.Ordinal)) return "energy";
            if (id.StartsWith("CardPlays", StringComparison.Ordinal)) return "plays";
            return "other";
        }

        /// <summary>Where a presence is: the space of a track it covers, or its land.</summary>
        public static string PresenceAt(PieceController presence)
        {
            if (presence.OwnerLocationController is PresenceTrackNodeController node)
                return Strings.F("track.from", Strings.Get("track." + Track(node)), Space(node));
            if (presence.NativeOwnerIslandLocation != null) return Pieces.Name(presence) + ", " + Lands.Name(presence.NativeOwnerIslandLocation);
            return Strings.Get("presence.destroyed");
        }

        /// <summary>A presence on a track as one to place: "energy track, gain 3 energy per turn".</summary>
        public static string PresenceToAdd(PieceController presence)
        {
            if (!(presence.OwnerLocationController is PresenceTrackNodeController node)) return PresenceAt(presence);
            string space = Space(node) ?? "";
            // Some spaces are an act already: "gain 2 energy once", "pay 2 energy to gain a power card".
            bool act = space.StartsWith("gain ", StringComparison.Ordinal) || space.StartsWith("pay ", StringComparison.Ordinal);
            return Strings.F("track.from", Strings.Get("track." + Track(node)), act ? space : Strings.F("presence.gain", space));
        }

        public static string Flat(string title) => title == null ? "" : System.Text.RegularExpressions.Regex.Replace(title, "\\s+", " ").Trim();
    }
}
