using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Decisions
{
    /// <summary>Which presence to place, then where: those on the tracks side by side, by what each uncovers;
    /// those on the island behind "Reposition on Island", as the game has them. With one presence to move,
    /// only where.</summary>
    internal sealed class PresenceDecision : Decision
    {
        private MovePresenceActivation A => (MovePresenceActivation)Activation;
        private MovePresenceActivationView V => (MovePresenceActivationView)View;

        public override IEnumerable<Choice> Choices()
        {
            var movable = A.PresenceChoices.ToList();
            if (movable.Count == 1) return Destinations(movable[0]);
            var choices = movable.Where(p => p.NativeOwnerIslandLocation == null).OrderBy(p => Allows(p.Identifier) ? 0 : 1).Select(p => new Choice
            {
                Id = p.Identifier, Subject = p, Label = () => Spirits.PresenceToAdd(p), State = () => Cost(p), Take = () => Aim(p),
                Unavailable = !Allows(p.Identifier), Row = "tracks",
            }).ToList();
            var moves = Moves(movable.Where(p => p.NativeOwnerIslandLocation != null)).ToList();
            if (choices.Count == 0) return moves;
            // The game's button for it, which it hides where the tutorial wants one presence of all.
            if (moves.Count > 0 && View.GetRestrictedChoice(Activation) == null)
                choices.Add(Choice.Button("reposition", () => Strings.Get("presence.reposition"), () => ChoiceSubmenuScreen.Open(Strings.Get("presence.reposition"),
                    moves.Select(m => new ChoiceOption(m.Label(), m.Take, m.State()) { Unavailable = m.Unavailable }).ToList())));
            return choices;
        }

        // Those on the island, a line for those alike in one land.
        private IEnumerable<Choice> Moves(IEnumerable<PieceController> pieces)
        {
            foreach (var land in pieces.GroupBy(p => p.NativeOwnerIslandLocation).OrderBy(g => Lands.All().IndexOf(g.Key)))
                foreach (var group in Pieces.Groups(land.OrderBy(p => Allows(p.Identifier) ? 0 : 1)))
                {
                    var g = group;
                    var first = g.Pieces[0];
                    bool allowed = Allows(first.Identifier);
                    yield return new Choice
                    {
                        Id = first.Identifier, Subject = first, State = () => Cost(first), Take = () => Aim(first), Unavailable = !allowed,
                        Land = allowed ? land.Key : null,
                        Label = () => g.Pieces.Count == 1 ? Move(first) : Strings.F("presence.move_one", g.Label, Lands.Name(land.Key)),
                    };
                }
        }

        private static string Move(PieceController presence) => Strings.F("presence.move", Pieces.Name(presence), Lands.Name(presence.NativeOwnerIslandLocation));

        private string Cost(PieceController presence)
        {
            int? energy = A.GetEnergyCostForPresence(presence);
            return energy > 0 ? Strings.F("cost.energy", energy) : null;
        }

        private void Aim(PieceController presence)
            => Decisions.Aim.Begin(this, new ActivationViewOf(View), presence.Identifier,
                () => To(presence), () => Destinations(presence));

        private static string To(PieceController presence)
            => presence.OwnerLocationController is PresenceTrackNodeController node ? Strings.F("presence.add_to", Strings.Get("track." + Spirits.Track(node)))
                : Strings.F("presence.move_to", presence.NativeOwnerIslandLocation != null ? Move(presence) : Spirits.PresenceAt(presence));

        private IEnumerable<Choice> Destinations(PieceController presence)
        {
            var lands = A.DestinationChoices.DistinctAndExpandCombinedLands().OrderBy(d => d is IslandLocationController land ? Lands.All().IndexOf(land) : -1)
                .Where(d => A.CanPresenceBeMovedToDestination(presence, d)).ToList();
            return lands.Where(d => AllowsDestination(d.Identifier)).Select(d => Choice.Of(d, () => V.ConfirmOrIntend(A, Allow, presence, d)))
                .Concat(lands.Where(d => !AllowsDestination(d.Identifier)).Select(d => Choice.Blocked(d)));
        }
    }
}
