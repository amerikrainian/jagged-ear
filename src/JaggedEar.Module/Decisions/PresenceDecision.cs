using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Strings;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Decisions
{
    /// <summary>Which presence to move, then where to: from the tracks, by what each uncovers; from the
    /// island, by its land. With one presence to move, only where.</summary>
    internal sealed class PresenceDecision : Decision
    {
        private MovePresenceActivation A => (MovePresenceActivation)Activation;
        private MovePresenceActivationView V => (MovePresenceActivationView)View;

        public override IEnumerable<Choice> Choices()
        {
            var movable = A.PresenceChoices.ToList();
            if (movable.Count == 1) return Destinations(movable[0]);
            var choices = new List<Choice>();
            foreach (var presence in movable.Where(p => p.NativeOwnerIslandLocation == null).OrderBy(p => Allows(p.Identifier) ? 0 : 1))
            {
                var p = presence;
                if (!Allows(p.Identifier))
                {
                    choices.Add(new Choice { Id = p.Identifier, Subject = p, Label = () => Spirits.PresenceAt(p), State = () => Cost(p), Unavailable = true });
                    continue;
                }
                choices.Add(new Choice { Id = p.Identifier, Subject = p, Label = () => Spirits.PresenceAt(p), State = () => Cost(p), Take = () => Aim(p) });
            }
            choices.AddRange(PerGroup(movable.Where(p => p.NativeOwnerIslandLocation != null), Aim));
            return choices;
        }

        private string Cost(PieceController presence)
        {
            int? energy = A.GetEnergyCostForPresence(presence);
            return energy > 0 ? Strings.F("cost.energy", energy) : null;
        }

        private void Aim(PieceController presence)
            => Decisions.Aim.Begin(this, new ActivationViewOf(View), presence.Identifier,
                () => Strings.F("presence.where", Spirits.PresenceAt(presence)), () => Destinations(presence));

        private IEnumerable<Choice> Destinations(PieceController presence)
        {
            var lands = A.DestinationChoices.DistinctAndExpandCombinedLands().OrderBy(d => d is IslandLocationController land ? Lands.All().IndexOf(land) : -1)
                .Where(d => A.CanPresenceBeMovedToDestination(presence, d)).ToList();
            return lands.Where(d => AllowsDestination(d.Identifier)).Select(d => Choice.Of(d, () => V.ConfirmOrIntend(A, Allow, presence, d)))
                .Concat(lands.Where(d => !AllowsDestination(d.Identifier)).Select(d => Choice.Blocked(d)));
        }
    }
}
