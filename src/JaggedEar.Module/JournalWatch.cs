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
        private float _changed;
        private float? _since;
        private readonly HashSet<JournalEntry> _turned = new HashSet<JournalEntry>(); // whose card was read out

        /// <summary>Whether all that happened has been told.</summary>
        public bool Settled => _since == null;

        public void Tick()
        {
            var gc = Live.Gc;
            if (gc == null) { _game = null; _since = null; return; }
            var journal = gc.Journal;
            int count = journal.JournalEntries.Count();
            if (gc != _game)
            {
                _game = gc;
                _told.Clear();
                _turned.Clear();
                foreach (var entry in journal.JournalEntries) _told.Add(entry);
                _count = count;
                _turn = gc.TurnIndex;
                _since = null;
                return;
            }
            float now = UnityEngine.Time.unscaledTime;
            if (count != _count)
            {
                _count = count;
                _changed = now;
                if (_since == null) _since = now;
            }
            // What a thing led to is folded into its own line once that is written ("paid 1 Energy" into
            // the card played): the journal is read when it rests, or at the latest soon after.
            if (_since == null || (now - _changed < 0.4f && now - _since < 1.5f)) return;
            // A card's elements are written well before the card played, whose line they belong in.
            if (Decisions.Open.Playing) return;
            _since = null;
            Tell(gc);
        }

        private void Tell(GameController gc)
        {
            int from = _turn;
            _turn = gc.TurnIndex;
            for (int turn = from; turn <= _turn; turn++)
            {
                var lines = gc.Journal.GetDisplayText(false, turn).ToDictionary(l => l.Item1, l => l.Item2);
                foreach (var entry in gc.Journal.JournalEntries.Where(e => e.TurnIndex == turn).ToList())
                {
                    if (_told.Contains(entry)) continue;
                    if (_turned.Add(entry)) Card(gc, entry);
                    if (!lines.TryGetValue(entry, out string text)) continue; // held until its effects are in, or folded away
                    _told.Add(entry);
                    if (entry.IsUndoRelated || string.IsNullOrWhiteSpace(text) || text.StartsWith("<i>Missing") || Repeated(gc, entry)) continue;
                    // The guide's words are heard as they are put to the player (TutorialScreen): here for the log.
                    if (entry is TextJournalEntry told && told.TutorialID != null) GameEvents.Events.Add(Screens.Game.TutorialScreen.Text(text));
                    else GameEvents.Raise(Kind(entry), Core.Text.Icons.Words(text));
                }
            }
        }

        // A power forgotten for one gained is written twice, by itself and with the gain, which has it all
        // (but for one discarded instead).
        private static bool Repeated(GameController gc, JournalEntry entry)
            => entry is MoveCardsJournalEntry move && move.MoveCardReason == Handelabra.SpiritIsland.Engine.MoveCardReason.ForgettingPowerCard
                && gc.Journal.JournalEntries.SkipWhile(e => e != entry).OfType<GainPowerCardJournalEntry>()
                    .Any(gain => gain.TurnIndex == entry.TurnIndex && gain.PowerCardForgotten != null && move.CardMovements.Any(m => m.Item1 == gain.PowerCardForgotten && m.Item3.LocationType != Handelabra.SpiritIsland.Engine.LocationType.Discard));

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
