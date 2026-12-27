using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core.Strings;

namespace JaggedEar.Module.Table
{
    /// <summary>The invaders' side in words: fear, terror, blight and the cards to come.</summary>
    internal static class Invaders
    {
        public static string Explore(GameController gc)
        {
            var next = gc.ExploreSlot.CardControllers.ToList();
            return Strings.F("invaders.slot.explore", next.Count == 0 ? Strings.Get("invaders.none") : Cards.Title(gc.ExploreSlot.TopCard), next.Count);
        }

        /// <summary>The cards in order of what comes: ravage, build, explore.</summary>
        public static string Slots(GameController gc)
            => string.Join(". ", Coming(gc).Select(Slot).Concat(new[] { Explore(gc) }));

        /// <summary>The slots before explore, soonest first; one the game keeps for an adversary only when
        /// it holds a card.</summary>
        public static IEnumerable<LocationController> Coming(GameController gc)
            => gc.InvaderCardSlots.Where(l => l != null && l != gc.ExploreSlot && (l == gc.RavageSlot || l == gc.BuildSlot || l.CardControllers.Any())).Reverse();

        public static string Slot(LocationController slot)
        {
            string name = "invaders.slot." + (slot == slot.GameController.RavageSlot ? "ravage" : slot == slot.GameController.BuildSlot ? "build" : "extra");
            var cards = slot.CardControllers.ToList();
            return Strings.F(name, cards.Count == 0 ? Strings.Get("invaders.none") : string.Join(", ", cards.Select(Cards.Title)));
        }

        public static string Fear(GameController gc)
            => Strings.F("fear.now", gc.FearGenerated, gc.GetFearRequiredForFearCard(null), gc.FearEarned.CardControllers.Count());

        /// <summary>Fear cards left before each terror level.</summary>
        public static IEnumerable<string> FearDetails(GameController gc)
        {
            int cards = 0;
            foreach (var card in gc.FearDeck.CardControllers)
            {
                if (card is TerrorLevelCardController terror) yield return Strings.F("fear.until", cards, terror.TerrorLevel);
                else cards++;
            }
            yield return Strings.F("fear.deck", cards);
        }

        public static string Terror(GameController gc) => gc.TerrorLevel > 3 ? Strings.Get("fear.won") : Strings.F("fear.level", gc.TerrorLevel);

        public static string Blight(GameController gc)
        {
            var card = gc.BlightCardController;
            return Strings.F(card.IsBlightedIsland ? "blight.blighted" : "blight.now", card.BlightLocation.NumberOfBlight);
        }
    }
}
