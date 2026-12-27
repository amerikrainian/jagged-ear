using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.Engine.Model;
using JaggedEar.Core.Events;
using JaggedEar.Core.Strings;
using JaggedEar.Module.Interop;

namespace JaggedEar.Module
{
    /// <summary>
    /// What happens, from the game's own journal, in the words of its journal panel: each entry raised
    /// once, when the panel would first show it (one with triggered effects waits for them). A game taken
    /// up again (loaded, undone) is a new one with its journal already written: that is history, not news.
    /// </summary>
    internal sealed class JournalWatch
    {
        private GameController _game;
        private readonly HashSet<JournalEntry> _told = new HashSet<JournalEntry>();
        private int _count, _turn;
        private string _phase;

        public void Tick()
        {
            var gc = Live.Gc;
            if (gc == null) { _game = null; return; }
            var journal = gc.Journal;
            int count = journal.JournalEntries.Count();
            if (gc != _game)
            {
                _game = gc;
                _told.Clear();
                foreach (var entry in journal.JournalEntries) _told.Add(entry);
                _count = count;
                _turn = gc.TurnIndex;
                _phase = null;
                return;
            }
            if (count == _count) return;
            foreach (var entry in journal.JournalEntries.Skip(_count).ToList()) Card(gc, entry);
            _count = count;
            int from = _turn;
            _turn = gc.TurnIndex;
            for (int turn = from; turn <= _turn; turn++)
                foreach (var line in journal.GetDisplayText(false, turn))
                {
                    if (!_told.Add(line.Item1) || line.Item1.IsUndoRelated) continue;
                    if (string.IsNullOrWhiteSpace(line.Item2) || line.Item2.StartsWith("<i>Missing")) continue;
                    // A phase's inner steps are entries of the same words.
                    if (line.Item1 is ChangeStateJournalEntry)
                    {
                        if (line.Item2 == _phase) continue;
                        _phase = line.Item2;
                    }
                    GameEvents.Raise(Kind(line.Item1), Core.Text.Icons.Words(line.Item2));
                }
        }

        // A card turned up and about to act: its rules, which the game holds up on the screen.
        private static void Card(GameController gc, JournalEntry entry)
        {
            switch (entry)
            {
                case ResolveFearCardJournalEntry fear when fear.StartOfResolution:
                    var body = fear.FearCardResolved.Body.ElementAtOrDefault(fear.TerrorLevel - 1);
                    GameEvents.Raise(EventKinds.Fear, Core.Text.Icons.Words(Strings.F("event.fear_card", fear.FearCardResolved.Title, fear.TerrorLevel, body)));
                    break;
                case ResolveEventCardJournalEntry happening when happening.StartOfResolution:
                    Turned(gc, EventKinds.EventCard, happening.EventCardResolved);
                    break;
                case FlipCardJournalEntry flip when flip.FlippedCard is BlightCard && flip.FlippedValueAfter && !flip.IsUndoRelated:
                    Turned(gc, EventKinds.Blight, flip.FlippedCard);
                    break;
            }
        }

        private static void Turned(GameController gc, EventKind kind, Card card)
        {
            var controller = gc.FindCardController(card);
            if (controller != null) GameEvents.Raise(kind, Core.Text.Icons.Words(Table.Cards.Title(controller) + ". " + Table.Cards.Body(controller)));
        }

        private static EventKind Kind(JournalEntry entry)
        {
            switch (entry)
            {
                case ChangeStateJournalEntry _: case GameSetupJournalEntry _: return EventKinds.Phase;
                case IInvaderActionJournalEntry _: case InvaderStateJournalEntry _: return EventKinds.Invaders;
                case AdjustFearGeneratedJournalEntry _: case ResolveFearCardJournalEntry _: return EventKinds.Fear;
                case ResolveEventCardJournalEntry _: return EventKinds.EventCard;
                case PowerJournalEntry _: case ModifyPowersJournalEntry _: return EventKinds.Power;
                case UseGrowthOptionJournalEntry _: return EventKinds.Growth;
                case PlayPowerCardJournalEntry _: case GainPowerCardJournalEntry _: case MoveCardsJournalEntry _: case RevealCardsJournalEntry _:
                case FlipCardJournalEntry _: case FlipCardStackJournalEntry _: case AddNewCardJournalEntry _: return EventKinds.Cards;
                case IChangeEnergyJournalEntry _: case IChangeElementsJournalEntry _: return EventKinds.Energy;
                case MovePresenceJournalEntry _: case MoveIncarnaJournalEntry _: case ChangeIncarnaEmpoweredJournalEntry _: return EventKinds.Presence;
                case AddBlightJournalEntry _: case RemoveBlightJournalEntry _: case MoveBlightJournalEntry _: return EventKinds.Blight;
                case DealDamageJournalEntry _: case UndoDamageJournalEntry _: case DestroyPiecesJournalEntry _: return EventKinds.Damage;
                case IMovePiecesJournalEntry _: case IAddPiecesJournalEntry _: case FlipTokenJournalEntry _: case DefendJournalEntry _:
                case CombineLandsJournalEntry _: case SeparateCombinedLandsJournalEntry _: return EventKinds.Pieces;
                case TextJournalEntry _: return EventKinds.Message;
                default: return EventKinds.Rule;
            }
        }
    }
}
