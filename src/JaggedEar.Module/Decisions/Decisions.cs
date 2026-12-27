using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core;
using JaggedEar.Module.Interop;

namespace JaggedEar.Module.Decisions
{
    /// <summary>The decisions open now, from the game's own set of live activations. An activation type
    /// without an adapter is logged once: it would otherwise be a dead end nobody hears of.</summary>
    internal static class Open
    {
        private static readonly Dictionary<Type, Func<Decision>> Kinds = new Dictionary<Type, Func<Decision>>
        {
            { typeof(SelectLocationActivation), () => new SelectLocationDecision() },
            { typeof(SelectPieceActivation), () => new SelectPieceDecision() },
            { typeof(SelectPiecesActivation), () => new SelectPiecesDecision() },
            { typeof(SelectCardActivation), () => new SelectCardDecision() },
            { typeof(SelectSpiritActivation), () => new SelectSpiritDecision() },
            { typeof(SelectBoardActivation), () => new SelectBoardDecision() },
            { typeof(SelectCornerActivation), () => new SelectCornerDecision() },
            { typeof(SelectEffectActivation), () => new SelectEffectDecision() },
            { typeof(ChooseNumberActivation), () => new ChooseNumberDecision() },
            { typeof(ChooseElementsActivation), () => new ChooseElementsDecision() },
            { typeof(ChoosePieceTypesForPiecesActivation), () => new PieceTypesDecision() },
            { typeof(SelectGrowthGroupActivation), () => new GrowthGroupDecision() },
            { typeof(UnlockGrowthGroupActivation), () => new GrowthGroupDecision() },
            { typeof(SpiritPhaseActivation), () => new GrowthDecision() },
            { typeof(UndoSpiritPhaseActivation), () => new GrowthDecision() },
            { typeof(PlayPowerCardActivation), () => new PlayCardDecision() },
            { typeof(UnplayPowerCardActivation), () => new UnplayCardDecision() },
            { typeof(UsePowerActivation), () => new PowerDecision() },
            { typeof(MovePresenceActivation), () => new PresenceDecision() },
            { typeof(GatherPiecesActivation), () => new GatherDecision() },
            { typeof(PushPiecesActivation), () => new PushDecision() },
            { typeof(DealDamageActivation), () => new DamageDecision() },
            { typeof(SetAdjacencyActivation), () => new AdjacencyDecision() },
            { typeof(AddNewBoardActivation), () => new AddBoardDecision() },
            { typeof(SpecialRuleActivation), () => new ActionDecision() },
            { typeof(ReminderCardActivation), () => new ActionDecision() },
            { typeof(ScenarioActivation), () => new ActionDecision() },
            { typeof(ContinueActivation), () => new ContinueDecision() },
            { typeof(StartOfGameActivation), null },
        };

        private static float? _aloneSince;
        private static readonly HashSet<Type> _unknown = new HashSet<Type>();

        private static float? _playingSince;

        /// <summary>Whether a card is on its way into play or back to the hand. The game takes a second over
        /// it, closing the other choices and opening them again, and writes what came of it last. Not for
        /// longer than that: a play that asks something of the player must be answered.</summary>
        public static bool Playing
        {
            get
            {
                var view = Live.View;
                if (view == null || !(IsPlay(view.IntentManager._processingIntent?.Activation)
                    || view._processingActivations.Any(a => IsPlay(a) && (a.ViewWillCallProceed || view.IntentManager.HasIntent(a)))))
                {
                    _playingSince = null;
                    return false;
                }
                if (_playingSince == null) _playingSince = UnityEngine.Time.unscaledTime;
                return UnityEngine.Time.unscaledTime - _playingSince < 3f;
            }
        }

        private static bool IsPlay(Activation activation) => activation is PlayPowerCardActivation || activation is UnplayPowerCardActivation;

        /// <summary>The activations the player can act on now.</summary>
        public static List<Activation> Activations()
        {
            var view = Live.View;
            if (view == null || !Live.Running) return new List<Activation>();
            return view._processingActivations.Where(a => a.CanBeUsedByView && !a.ViewWillCallProceed && !view.IsActivationPrevented(a)
                && !view.IntentManager.HasIntent(a) && !(a.IsExclusive && a.HasViewGivenInfo)).OrderBy(a => a.InstanceNumber).ToList();
        }

        /// <summary>The decisions open now; an aim, while one is being taken, alone in front of them. None
        /// while the tutorial has words waiting, as the game would let no choice through, or while a card is
        /// being played.</summary>
        public static List<Decision> All()
        {
            if (Screens.Game.TutorialScreen.Holds || Playing) return new List<Decision>();
            var open = Activations();
            Aim.Tick(open);
            if (Aim.Current != null) return new List<Decision> { Aim.Current };
            var all = new List<Decision>();
            foreach (var activation in open)
            {
                if (!Kinds.TryGetValue(activation.GetType(), out var make))
                {
                    if (_unknown.Add(activation.GetType())) CoreLog.Error("decisions: no adapter for " + activation.GetType().Name + ": " + activation);
                    continue;
                }
                var view = make == null ? null : Live.View.ActivationViewFactory.GetViewForActivation(activation, Live.View);
                if (view != null) all.Add(make().Bind(activation, view));
            }
            var undos = all.OfType<GrowthDecision>().Where(d => d.IsUndo).ToList();
            var folded = undos.GroupBy(d => d.Spirit).Select(g => new UndoGrowthDecision(g.ToList(),
                all.OfType<GrowthGroupDecision>().FirstOrDefault(s => ((SelectGrowthGroupActivation)s.Activation).SpiritController == g.Key && !(s.Activation is UnlockGrowthGroupActivation)))).ToList();
            all.RemoveAll(d => d.IsSettled || undos.Contains(d));
            all.AddRange(folded);
            // What can be taken back is no question by itself: alone, it is on its way out with the phase,
            // unless it goes on being all there is.
            if (all.Count == 0 || all.Any(d => d.Rank < 5)) _aloneSince = null;
            else
            {
                if (_aloneSince == null) _aloneSince = UnityEngine.Time.unscaledTime;
                if (UnityEngine.Time.unscaledTime - _aloneSince < 2f) all.Clear();
            }
            // While something must be settled first, the rest only waits.
            return all.Any(d => d.IsExclusive) ? all.Where(d => d.IsExclusive).ToList() : InOrder(all);
        }

        // Questions first, then what each spirit may do, spirit by spirit, then the way on, then what can
        // be taken back.
        private static List<Decision> InOrder(List<Decision> all)
        {
            var seats = Live.Spirits.ToList();
            return all.OrderBy(d => d.Rank == 0 ? 0 : d.Rank < 4 ? 1 : d.Rank).ThenBy(d => d.Owner == null ? -1 : seats.IndexOf(d.Owner)).ThenBy(d => d.Rank).ToList();
        }

        /// <summary>The game's way on, when it offers one.</summary>
        public static ContinueDecision Continue()
            => All().OfType<ContinueDecision>().FirstOrDefault(c => c.Buttons().Any());

        /// <summary>The choices that lie in a land.</summary>
        public static List<Choice> In(IslandLocationController land)
            => All().Where(d => !(d is ContinueDecision)).SelectMany(d => d.Choices()).Where(c => c.Land != null && c.Land.Equals(land)).ToList();
    }
}
