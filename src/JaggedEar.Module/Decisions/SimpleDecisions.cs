using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.Text;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Decisions
{
    internal sealed class SelectLocationDecision : Decision
    {
        public override IEnumerable<Choice> Choices()
        {
            var a = (SelectLocationActivation)Activation;
            foreach (var place in Allowed(a.LocationChoices.DistinctAndExpandCombinedLands()).OrderBy(l => l is IslandLocationController land ? Lands.All().IndexOf(land) : -1))
            {
                var p = place;
                int? amount = a.GetAssociatedAmount(p);
                yield return Choice.Of(p, () => Submit(p), amount.HasValue ? () => amount.Value.ToString() : (Func<string>)null);
            }
            foreach (var place in a.LocationChoices.DistinctAndExpandCombinedLands().Where(l => !Allows(l.Identifier))) yield return Choice.Blocked(place);
        }
    }

    internal sealed class SelectPieceDecision : Decision
    {
        public override IEnumerable<Choice> Choices() => PerGroup(((SelectPieceActivation)Activation).PieceChoices, p => Submit(p));
    }

    internal sealed class SelectCardDecision : Decision
    {
        public override IEnumerable<Choice> Choices()
            => Allowed(((SelectCardActivation)Activation).CardChoices).Select(c => Choice.Of(c, () => Submit(c), () => Place(c)))
                .Concat(((SelectCardActivation)Activation).CardChoices.Where(c => !Allows(c.Identifier)).Select(c => Choice.Blocked(c, () => Place(c))));

        // Where the card is, when the choice spans places ("hand", "discard").
        private string Place(CardController card)
        {
            var places = ((SelectCardActivation)Activation).CardChoices.Select(c => c.OwnerLocationController).Distinct().ToList();
            if (places.Count < 2) return null;
            var at = card.OwnerLocationController;
            return Strings.Get(at.IsHand ? "cards.hand" : at.IsDiscard ? "cards.discard" : at.IsPlayArea ? "cards.in_play" : "cards.elsewhere");
        }
    }

    internal sealed class SelectSpiritDecision : Decision
    {
        public override IEnumerable<Choice> Choices()
        {
            var a = (SelectSpiritActivation)Activation;
            return Allowed(a.SpiritChoices).Select(s => Choice.Of(s, () => Submit(s), () => a.GetAssociatedAmount(s)?.ToString()));
        }
    }

    internal sealed class SelectBoardDecision : Decision
    {
        public override IEnumerable<Choice> Choices()
            => Allowed(((SelectBoardActivation)Activation).BoardChoices).Select(b => new Choice
            {
                Id = b.Identifier, Subject = b, Label = () => Strings.F("board.name", b.ShortTitle), Take = () => Submit(b),
            });
    }

    internal sealed class SelectCornerDecision : Decision
    {
        public override IEnumerable<Choice> Choices()
            => ((SelectCornerActivation)Activation).CornerChoices.Select(c => new Choice
            {
                Id = c.Identifier, Subject = c, Label = () => string.Join(", ", c.LandControllersForCorner.Select(Lands.Name)), Take = () => Submit(c),
            });
    }

    internal sealed class SelectEffectDecision : Decision
    {
        public override IEnumerable<Choice> Choices()
        {
            var a = (SelectEffectActivation)Activation;
            foreach (var effect in Allowed(a.EffectChoices))
            {
                var e = effect;
                yield return new Choice { Id = e.Identifier, Label = () => Spirits.Flat(e.Description), Take = () => Submit(e), Details = () => About(a, e) };
            }
        }

        // The card or power the choice comes from: its rules are what the choice is read against.
        private static IEnumerable<string> About(SelectEffectActivation a, Effect effect)
        {
            var card = a.AssociatedCard ?? a.SourceCardController ?? effect.SourceController as CardController;
            if (card != null)
            {
                yield return Cards.Title(card);
                yield return Cards.Body(card);
            }
            else if (a.SourcePowerController != null)
            {
                yield return a.SourcePowerController.Title;
                yield return Cards.Effect(a.SourcePowerController);
            }
            if (a.AssociatedIslandLocation != null) yield return Table.Readouts.Land.Line(Lands.Facts(a.AssociatedIslandLocation));
        }
    }

    internal sealed class ChooseNumberDecision : Decision
    {
        public override IEnumerable<Choice> Choices()
        {
            var a = (ChooseNumberActivation)Activation;
            var numbers = a.PossibleChoices ?? Enumerable.Range(a.Minimum ?? 0, Math.Max(0, (a.Maximum ?? 0) - (a.Minimum ?? 0) + 1));
            return numbers.Select(n => Choice.Button("number:" + n, () => n.ToString(), () => Submit(n)));
        }
    }

    internal sealed class ChooseElementsDecision : Decision
    {
        private ChooseElementsActivation A => (ChooseElementsActivation)Activation;
        private List<ElementType> Chosen => ((ChooseElementsActivationView)View)._selectedElements.TryGetValue(A, out var list) ? list : new List<ElementType>();

        public override IEnumerable<Choice> Choices()
        {
            var view = (ChooseElementsActivationView)View;
            foreach (var element in A.AllowedElements.Distinct().OrderBy(e => e))
            {
                var e = element;
                yield return new Choice
                {
                    Id = "element:" + e,
                    Label = () => Strings.Get("element." + e.ToString().ToLowerInvariant()),
                    State = () => Count(e) > 0 ? Strings.F("choice.chosen", Count(e)) : null,
                    StateFirst = true, Toggles = true,
                    Enabled = () => view.IsElementSelectable(A, e),
                    Take = () => Add(e),
                };
            }
        }

        private int Count(ElementType e) => Chosen.Count(x => x == e);

        // As the game's own buttons: the choice is made when the last element asked for is in.
        private void Add(ElementType element)
        {
            var chosen = Chosen;
            if (!A.AllowRepeatElements && chosen.Contains(element)) return;
            chosen.Add(element);
            bool all = A.ChooseElementsReason == ChooseElementsReason.DiscardMarkers && A.Spirit.ElementMarkers.Values.Sum() == chosen.Count;
            if (chosen.Count == A.NumberOfElementsToChoose || all) Submit(chosen);
        }

        public override IEnumerable<Choice> Buttons()
        {
            foreach (var button in base.Buttons()) yield return button;
            if (A.ChooseElementsReason == ChooseElementsReason.DiscardMarkers && A.IsOptional && A.NumberOfElementsToChoose.HasValue)
                yield return Choice.Button("finish", () => Strings.Get("decision.finish"), () => Submit(Chosen));
        }
    }

    /// <summary>One of several: a spirit's growth groups, those not open to it now marked so, or those it
    /// may unlock.</summary>
    internal sealed class GrowthGroupDecision : Decision
    {
        public override int Rank => 1;

        // The game keeps the chosen group's selection open while its options are used.
        public override bool IsSettled => !Choices().Any(c => !c.Unavailable);
        public override string Prompt => base.Prompt ?? Strings.Get("growth.choose");

        public override IEnumerable<Choice> Choices()
        {
            var select = (SelectGrowthGroupActivation)Activation;
            var open = Allowed(select.GrowthGroupChoices).Where(g => !g.HasBeenUsedThisTurn).ToList();
            foreach (var group in select is UnlockGrowthGroupActivation ? select.GrowthGroupChoices : select.SpiritController.AllGrowthGroupControllers)
            {
                var g = group;
                bool unavailable = !open.Contains(g);
                yield return new Choice
                {
                    Id = g.Identifier, Subject = g, Label = () => Spirits.Growth(g), Take = () => Submit(g), Unavailable = unavailable,
                    // Why, when there is more to say than that it is unavailable: used, locked.
                    State = () => unavailable && !g.HasBeenUsedThisTurn && !(g.HasLocking && g.IsUnlocked == false) ? null : Spirits.GrowthState(g),
                    Details = () => g.GrowthOptionControllers.Select(Spirits.Growth),
                };
            }
        }

        /// <summary>The groups used this turn that may be taken back whole, as the button across them does;
        /// one of a single part is that part.</summary>
        public IEnumerable<ChoiceOption> Undos()
            => Activation is UnlockGrowthGroupActivation ? Enumerable.Empty<ChoiceOption>()
                : Allowed(((SelectGrowthGroupActivation)Activation).GrowthGroupChoices).Where(g => g.HasBeenUsedThisTurn && g.GrowthOptionControllers.Count > 1)
                    .Select(g => new ChoiceOption(Strings.F("growth.undo_all", Spirits.Growth(g)), () => Submit(g)));
    }

    /// <summary>What a spirit may take back of its growth: one line that opens a list, as the game folds its
    /// growth panel into a button once growth is done.</summary>
    internal sealed class UndoGrowthDecision : Decision
    {
        private readonly List<GrowthDecision> _parts;
        private readonly GrowthGroupDecision _groups;

        public UndoGrowthDecision(List<GrowthDecision> parts, GrowthGroupDecision groups)
        {
            _parts = parts;
            _groups = groups;
            Bind(parts[0].Activation, null);
        }

        private SpiritController Spirit => ((SpiritPhaseActivation)Activation).SpiritWithGrowth;

        // One line whichever parts are left.
        public override string Key => "UndoGrowth:" + Spirit.Identifier;
        public override int Rank => 6;
        public override string Prompt => null;

        public override IEnumerable<Choice> Choices()
        {
            yield return Choice.Button("undo", Title, () => ChoiceSubmenuScreen.Open(Title(),
                (_groups?.Undos() ?? Enumerable.Empty<ChoiceOption>()).Concat(_parts.Select(p => p.Option())).ToList()));
        }

        public override IEnumerable<Choice> Buttons() { yield break; }

        private string Title() => Owner != null ? Owner.ShortTitle + ": " + Strings.Get("growth.undo") : Strings.Get("growth.undo");
    }

    /// <summary>A growth option to use, or one to take back (in <see cref="UndoGrowthDecision"/>'s list).</summary>
    internal sealed class GrowthDecision : Decision
    {
        private SpiritPhaseActivation A => (SpiritPhaseActivation)Activation;
        public bool IsUndo => Activation is UndoSpiritPhaseActivation;
        public SpiritController Spirit => A.SpiritWithGrowth;
        public override int Rank => IsUndo ? 5 : 1;

        public override string Prompt => Strings.Get("growth.option");

        public ChoiceOption Option() => new ChoiceOption(Spirits.Growth(A.GrowthOptionController), () => Submit());

        public override IEnumerable<Choice> Choices()
        {
            var option = A.GrowthOptionController;
            yield return new Choice
            {
                Id = Activation.Identifier, Subject = option, Take = () => Submit(),
                Label = () => Spirits.Growth(option),
            };
        }
    }

    /// <summary>A card to play from hand, or one played to take back.</summary>
    internal sealed class PlayCardDecision : Decision
    {
        public override int Rank => 2;

        public override IEnumerable<Choice> Choices()
        {
            var card = ((PlayPowerCardActivation)Activation).PowerCardToPlay;
            yield return Choice.Of(card, () => Submit());
        }
    }

    internal sealed class UnplayCardDecision : Decision
    {
        public override int Rank => 5;
        public override string Prompt => Strings.Get("cards.unplay");

        public override IEnumerable<Choice> Choices()
        {
            var card = ((UnplayPowerCardActivation)Activation).PowerCardToUnplay;
            yield return new Choice { Id = Activation.Identifier, Subject = card, Label = () => Strings.F("cards.unplay_one", card.Title), Take = () => Submit() };
        }
    }

    /// <summary>A special rule, a scenario's action, a reminder card: one thing to do, or to leave.</summary>
    internal sealed class ActionDecision : Decision
    {
        public override int Rank => 3;
        public override string Prompt => Strings.Get("decision.actions");

        public override IEnumerable<Choice> Choices()
        {
            switch (Activation)
            {
                case SpecialRuleActivation rule:
                    yield return new Choice
                    {
                        Id = Activation.Identifier, Label = () => rule.SpecialRuleController.Title, Take = () => Submit(),
                        Details = () => new[] { Cards.Join(rule.SpecialRuleController.SpecialRule.Body) },
                    };
                    break;
                case ReminderCardActivation reminder:
                    yield return Choice.Of(reminder.ReminderCard, () => Submit());
                    break;
                case ScenarioActivation scenario:
                    var view = (ScenarioActivationView)View;
                    yield return new Choice
                    {
                        Id = Activation.Identifier, Label = () => scenario.ButtonTitle ?? scenario.Title,
                        // Its button gives the game's warnings first; a benefit on the card has none.
                        Take = () => { if (scenario.Index.HasValue) Submit(view.GetInvolvedSpirits(scenario)); else view.ActivationButton.Button.onClick.Invoke(); },
                        Details = () => new[] { Cards.Body(scenario.Scenario) },
                    };
                    break;
            }
        }
    }

    /// <summary>The way on: finish the phase, finish playing cards. The game's own button, with the
    /// warnings it gives of things left undone.</summary>
    internal sealed class ContinueDecision : Decision
    {
        public override int Rank => 4;

        private ContinueActivationView V => (ContinueActivationView)View;

        public override string Prompt => null;

        public override IEnumerable<Choice> Choices() { yield break; }

        public override IEnumerable<Choice> Buttons()
        {
            if (V.ShouldShowButton((ContinueActivation)Activation))
                yield return Choice.Button("continue", () => Icons.Words(V.ContinueButton.Label.text), Continue);
        }

        public void Continue()
        {
            if (V._callbacks.TryGetValue((ContinueActivation)Activation, out var press)) press();
        }
    }
}
