using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.Engine.Model;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Settings;
using JaggedEar.Core.Strings;
using JaggedEar.Core.Text;

namespace JaggedEar.Module.Table
{
    /// <summary>Cards and powers in words, from their definitions: nothing is read off a picture.</summary>
    internal static class Cards
    {
        public static string Join(IEnumerable<string> body) => body == null ? null : string.Join("\n", body.Where(l => !string.IsNullOrWhiteSpace(l)));

        public static string Elements(IEnumerable<ElementType> types)
        {
            if (types == null) return null;
            string text = string.Join(", ", types.OrderBy(t => t).Select(t => Strings.Get("element." + t.ToString().ToLowerInvariant())));
            return text.Length > 0 ? text : null;
        }

        /// <summary>"2 sun, 1 water".</summary>
        public static string Elements(ElementSet set)
        {
            if (set == null) return null;
            string text = string.Join(", ", set.Where(kv => kv.Value > 0).OrderBy(kv => kv.Key)
                .Select(kv => kv.Value + " " + Strings.Get("element." + kv.Key.ToString().ToLowerInvariant())));
            return text.Length > 0 ? text : null;
        }

        /// <summary>How far a power reaches and from where: "range 1 from sacred site"; null for none.</summary>
        private static string Range(PowerController power)
        {
            if (!power.RangeDistance.HasValue) return null;
            string range = power.RangeSecondary.HasValue ? Strings.F("power.range_two", power.RangeDistance, power.RangeSecondary) : Strings.F("power.range", power.RangeDistance);
            string from = power.RangeLandTypes != null && power.RangeLandTypes.Any()
                ? string.Join(" or ", power.RangeLandTypes.Select(t => Strings.Get("land." + t.ToString().ToLowerInvariant()))) + (power.RangeSacredSite ? " " + Strings.Get("land.sacred_site") : "")
                : power.RangeSacredSite ? Strings.Get("land.sacred_site") : null;
            return from != null ? Strings.F("power.range_from", range, from) : range;
        }

        /// <summary>A power's range and target: "range 1 from sacred site, land with dahan".</summary>
        public static string Reach(PowerController power)
        {
            var parts = new List<string>();
            string range = Range(power);
            if (range != null) parts.Add(range);
            string target = power.GetTargetType().ToString();
            if (target == nameof(TargetType.AnotherSpirit) && (power.GameController?.IsSoloMode ?? false)) target = nameof(TargetType.AnySpirit);
            parts.Add(Targets.Words(target));
            return string.Join(", ", parts);
        }

        public static string Speed(PowerController power) => Strings.Get(power.Speed ? "power.fast" : "power.slow");

        public static string Effect(PowerController power)
        {
            string body = Join(power.GetDynamicBody() ?? power.Body);
            string cost = power.GetAdditionalCostDisplayText(power.OwnerSpiritController);
            if (!string.IsNullOrEmpty(cost)) body = Strings.F("power.cost_to_use", cost) + "\n" + body;
            if (!string.IsNullOrEmpty(power.ConditionalTitle)) body += "\n" + power.ConditionalTitle + ": " + Join(power.ConditionalBody);
            return body;
        }

        /// <summary>One elemental threshold: "2 sun, 1 water: Push 1 dahan", "met" ahead when it is.</summary>
        public static string Threshold(PowerController power, PowerElementOptionController option)
            => Met(power, option) ? Strings.F("power.met", Rule(power, option)) : Rule(power, option);

        /// <summary>A threshold, whether met or not.</summary>
        public static string Rule(PowerController power, PowerElementOptionController option)
            => Costs(option) + ": " + Join(power.GetDynamicElementOptionBody(option) ?? option.Body);

        /// <summary>What a threshold takes: "2 sun, 1 water".</summary>
        public static string Costs(PowerElementOptionController option)
        {
            var costs = new List<string>();
            string elements = Elements(option.CostElements);
            if (elements != null) costs.Add(option.RequiresAllElementTypes ? elements : elements.Replace(", ", " or "));
            if (option.CostEnergy > 0) costs.Add(Strings.F("cost.energy", option.CostEnergy));
            if (option.CostBeast > 0) costs.Add(Pieces.Counted(option.CostBeast, "beast"));
            if (option.CostDestroyedPresence > 0) costs.Add(Strings.F("cost.destroyed_presence", option.CostDestroyedPresence));
            if (option.CostPowerCards > 0) costs.Add(Strings.F("cost.cards", option.CostPowerCards));
            return string.Join(", ", costs);
        }

        public static bool Met(PowerController power, PowerElementOptionController option)
        {
            var spirit = power.OwnerSpiritController;
            return spirit != null && power.GameController != null && power.GameController.HasGameStarted
                && power.GameController.DoesPowerMeetElementalThreshold(null, power, null, null, option, null);
        }

        private static string Thresholds(PowerController power)
        {
            var options = power.PowerElementOptionControllers;
            return options == null || options.Count == 0 ? null : string.Join("\n", options.Select(o => Threshold(power, o)));
        }

        private static string MetCount(PowerController power)
        {
            var options = power.PowerElementOptionControllers;
            if (options == null || options.Count == 0) return null;
            return Strings.F("power.thresholds_met", options.Count(o => Met(power, o)), options.Count);
        }

        /// <summary>A power card. <paramref name="state"/> says what stands with it now, or null.</summary>
        public static List<Fact> Power(PowerCardController card, Func<string> state = null)
        {
            var power = card.PowerController;
            return new List<Fact>
            {
                new Fact("name", () => card.Title),
                new Fact("state", state ?? (() => null)),
                new Fact("cost", () => Strings.F("card.cost", card.EnergyCost)) { Short = () => card.EnergyCost.ToString() },
                new Fact("speed", () => Speed(power)),
                new Fact("elements", () => Elements(card.ElementTypes)),
                new Fact("reach", () => Reach(power)) { Short = () => Range(power) },
                new Fact("type", () => Strings.Get("card." + card.PowerType.ToString().ToLowerInvariant())),
                new Fact("effect", () => Effect(power)) { OwnLine = true },
                new Fact("thresholds", () => Thresholds(power)) { OwnLine = true, Short = () => MetCount(power) },
            };
        }

        public static List<Fact> Innate(PowerController power, Func<string> state = null) => new List<Fact>
        {
            new Fact("name", () => power.Title),
            new Fact("state", state ?? (() => null)),
            new Fact("speed", () => Speed(power)),
            new Fact("met", () => MetCount(power)),
            new Fact("reach", () => Reach(power)) { Short = () => Range(power) },
            new Fact("effect", () => Effect(power)) { OwnLine = true },
            new Fact("thresholds", () => Thresholds(power)) { OwnLine = true, Short = () => MetCount(power) },
        };

        /// <summary>Any other card: its title, then its rules.</summary>
        public static List<Fact> Other(CardController card, Func<string> state = null) => new List<Fact>
        {
            new Fact("name", () => Title(card)),
            new Fact("state", state ?? (() => null)),
            new Fact("effect", () => Body(card)) { OwnLine = true },
        };

        /// <summary>An adversary with every level it has, not only those a game has in force.</summary>
        public static List<Fact> Every(AdversaryController card) => new List<Fact>
        {
            new Fact("name", () => Title(card)),
            new Fact("effect", () => Adversary(card, all: true)) { OwnLine = true },
        };

        public static string Title(CardController card)
        {
            switch (card)
            {
                case InvaderCardController invader: return InvaderTitle(invader);
                case BlightCardController blight:
                    return blight.IsFlipped ? blight.Title : Strings.Get("blight.healthy");
                case FearCardController fear when !fear.IsFlipped && !fear.IsKnown: return fear.BaseModel is Handelabra.SpiritIsland.Engine.Model.Card c ? c.UnknownTitle : fear.Title;
                case TerrorLevelCardController terror: return Strings.F("fear.level", terror.TerrorLevel);
                default: return card.Title;
            }
        }

        public static string InvaderTitle(InvaderCardController card)
        {
            if (!card.IsFlipped && !card.IsKnown) return Strings.F("invaders.unknown", card.Stage);
            string lands = card.LandTypes != null && card.LandTypes.Any()
                ? string.Join(Strings.Get("invaders.and"), card.LandTypes.Select(t => Strings.Get("land." + t.ToString().ToLowerInvariant()))) : card.Title;
            string title = Strings.F("invaders.card", lands, card.Stage);
            return card.Escalation && card.GameController?.LeadingAdversary != null ? Strings.F("invaders.escalation", title) : title;
        }

        public static string Body(CardController card)
        {
            switch (card)
            {
                case FearCardController fear:
                    if (!fear.IsFlipped && !fear.IsKnown) return null;
                    return string.Join("\n", fear.Body.Select((b, i) => Strings.F("fear.at_level", i + 1, b)));
                case BlightCardController blight:
                    int? number = blight.IsFlipped ? blight.FlippedNumberPerStartingBoard : blight.HealthyIslandNumberPerStartingBoard;
                    string effect = blight.IsFlipped && !string.IsNullOrEmpty(blight.FlippedEffectBody) ? "\n" + blight.FlippedEffectTitle + ": " + blight.FlippedEffectBody : "";
                    return Strings.F("blight.per_board", number) + "\n" + Join(blight.IsFlipped ? blight.FlippedBody : blight.HealthyIslandBody) + effect;
                case InvaderCardController invader: return Join(invader.Body);
                case TerrorLevelCardController terror: return Victory(terror);
                case EventCardController happening: return Event(happening);
                case PowerCardController power: return Effect(power.PowerController);
                case AdversaryController adversary: return Adversary(adversary);
                case ScenarioController scenario: return Scenario(scenario);
                default: return null;
            }
        }

        public static string Victory(TerrorLevelCardController terror)
        {
            string special = terror.GameController.ScenarioController?.GetTerrorLevelVictoryText(terror.TerrorLevel);
            if (special != null) return Strings.F("fear.victory", special);
            var gone = terror.VictoryConditions?.Select(v => Strings.Get("victory." + v.ToString().ToLowerInvariant())).ToList();
            return gone == null || gone.Count == 0 ? null : Strings.F("fear.victory", string.Join(", ", gone));
        }

        private static string Event(EventCardController card)
        {
            var lines = new List<string>();
            foreach (var section in card.EventCard.EventSections)
            {
                if (!string.IsNullOrEmpty(section.Title)) lines.Add(section.Title);
                string body = Join(section.EventSectionBody ?? section.MainBody);
                if (!string.IsNullOrEmpty(body)) lines.Add(body);
                foreach (var choice in section.EventSectionChoices ?? Enumerable.Empty<Handelabra.SpiritIsland.Engine.Model.EventChoice>())
                    lines.Add((string.IsNullOrEmpty(choice.Title) ? "" : choice.Title + ": ") + Join(choice.ChoiceBody));
            }
            return string.Join("\n", lines);
        }

        /// <summary>An adversary's rules: the levels in force, or every one to choose among.</summary>
        public static string Adversary(AdversaryController a, bool all = false)
        {
            var lines = new List<string>();
            if (!string.IsNullOrEmpty(a.AdditionalLossConditionTitle)) lines.Add(a.AdditionalLossConditionTitle + ": " + a.DynamicAdditionalLossCondition);
            if (!string.IsNullOrEmpty(a.StageIIEscalationTitle)) lines.Add(a.StageIIEscalationTitle + ": " + a.DynamicStageIIEscalationBody);
            foreach (var level in a.AdversaryLevelControllers)
                if (all || a.Level == null || level.LevelNumber <= a.Level) lines.Add(Strings.F("adversary.level", level.LevelNumber, level.GameEffectTitle, level.GameEffectBody));
            return string.Join("\n", lines);
        }

        // The rules, from its back, ahead of the front's advice on whom it suits.
        private static string Scenario(ScenarioController s)
        {
            var lines = new List<string>();
            foreach (var section in (s.BackBodySections ?? Enumerable.Empty<Handelabra.SpiritIsland.Engine.Model.Definitions.BodySectionDefinition>())
                .Concat(s.FrontBodySections ?? Enumerable.Empty<Handelabra.SpiritIsland.Engine.Model.Definitions.BodySectionDefinition>()))
                lines.Add((string.IsNullOrEmpty(section.Title) ? "" : section.Title + ": ") + Join(section.Body));
            return string.Join("\n", lines);
        }
    }
}
