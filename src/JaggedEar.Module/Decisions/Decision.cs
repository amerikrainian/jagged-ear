using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Strings;
using JaggedEar.Core.Text;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Decisions
{
    /// <summary>
    /// A decision the game waits on: one of its live <see cref="Activation"/>s with the view that shows
    /// it. A subclass per kind lists the choices; taking one goes the way a click on it goes, through the
    /// view's <c>IntendActivation</c>. Built fresh from the game each time it is asked for; what the player
    /// has set and not yet submitted is kept by activation (<see cref="Drafts"/>).
    /// </summary>
    internal abstract class Decision
    {
        public Activation Activation { get; private set; }
        protected ActivationView View { get; private set; }

        public Decision Bind(Activation activation, ActivationView view)
        {
            Activation = activation;
            View = view;
            return this;
        }

        public virtual string Key => Activation.GetType().Name + Activation.InstanceNumber;

        /// <summary>Whether the game does nothing else until this is settled.</summary>
        public virtual bool IsExclusive => Activation.IsExclusive;

        /// <summary>Whether it is already answered and only lingers in the game's set.</summary>
        public virtual bool IsSettled => false;

        /// <summary>Where it stands among what is open: a question just put to the player first, then what
        /// they may do in their own time, then the way on (4), then what they may take back (5).</summary>
        public virtual int Rank => 0;

        /// <summary>The spirit it falls to, when it is one spirit's and there are several.</summary>
        public SpiritController Owner
        {
            get
            {
                if (Interop.Live.Spirits.Count() < 2) return null;
                var makers = Activation.DecisionMakers?.ToList();
                return makers != null && makers.Count == 1 ? makers[0] : null;
            }
        }

        /// <summary>The prompt with whose it is, when that needs saying.</summary>
        public string Asks => Owner != null && !string.IsNullOrEmpty(Prompt) ? Owner.ShortTitle + ": " + Prompt : Prompt;

        /// <summary>What is asked, in the game's words less the mouse.</summary>
        public virtual string Prompt => Prompts.Short(View.GetHintText(Activation)) ?? Prompts.Short(Activation.Title);

        public abstract IEnumerable<Choice> Choices();

        /// <summary>The ways to be done with it: finish, skip.</summary>
        public virtual IEnumerable<Choice> Buttons()
        {
            if (CanSkip) yield return Choice.Button("skip", () => Icons.Words(View.GetSkipButtonText(Activation)), Skip);
        }

        protected bool CanSkip => View.SkipButton != null && Allows("skip") && View.ShouldShowSkipButton(Activation) == true;

        protected virtual void Skip() => View.IntendActivation(Activation, Allow, null);

        protected bool Allow => View.GetAllowProceed(Activation);

        protected void Submit(params object[] info) => View.IntendActivation(Activation, Allow, info);

        // ---- the tutorial's narrowing ----

        /// <summary>Whether the tutorial, when one runs, lets this be chosen.</summary>
        protected bool Allows(string identifier)
        {
            var list = View.GetRestrictedChoiceList(Activation);
            if (list != null && !list.Contains(identifier)) return false;
            string one = View.GetRestrictedChoice(Activation);
            return one == null || one == identifier;
        }

        /// <summary>Whether the tutorial waits for all it lets be chosen: stopping short would leave its
        /// next step waiting for what can no longer happen.</summary>
        protected bool WantsAll
        {
            get
            {
                var list = View.GetRestrictedChoiceList(Activation);
                return list != null ? !list.Contains("skip") : View.GetRestrictedDestination(Activation) != null;
            }
        }

        protected IEnumerable<T> Allowed<T>(IEnumerable<T> things) where T : BaseController => things.Where(t => Allows(t.Identifier));

        protected bool AllowsDestination(string identifier)
        {
            string only = View.GetRestrictedDestination(Activation);
            return only == null || only == identifier;
        }

        /// <summary>Choices for pieces, those alike in one land as one: taking it takes the first.</summary>
        protected IEnumerable<Choice> PerGroup(IEnumerable<PieceController> pieces, Action<PieceController> take)
        {
            foreach (var land in Allowed(pieces).GroupBy(p => p.NativeOwnerIslandLocation).OrderBy(g => Lands.All().IndexOf(g.Key)))
                foreach (var group in Pieces.Groups(land))
                {
                    var g = group;
                    var first = g.Pieces[0];
                    yield return new Choice
                    {
                        Id = first.Identifier,
                        Subject = first,
                        Land = land.Key,
                        Label = () => At(g.Label, land.Key, first),
                        Take = () => take(first),
                    };
                }
            foreach (var blocked in Blocked(pieces, placed: true)) yield return blocked;
        }

        /// <summary>The pieces the tutorial keeps the player from, listed as unavailable: without them the
        /// question ("push explorers, up to 2") would seem to be about nothing.</summary>
        protected IEnumerable<Choice> Blocked(IEnumerable<PieceController> pieces, bool placed, Func<PieceGroup, string> state = null)
        {
            foreach (var land in pieces.Where(p => !Allows(p.Identifier)).GroupBy(p => p.NativeOwnerIslandLocation).OrderBy(g => Lands.All().IndexOf(g.Key)))
                foreach (var group in Pieces.Groups(land))
                {
                    var g = group;
                    var first = g.Pieces[0];
                    // No land given: the map marks where something can be chosen.
                    yield return new Choice
                    {
                        Id = first.Identifier,
                        Subject = first,
                        Label = () => placed ? At(g.Label, land.Key, first) : g.Label,
                        State = state == null ? (Func<string>)null : () => state(g),
                        Unavailable = true,
                    };
                }
        }

        protected static string At(string label, IslandLocationController land, PieceController piece)
            => land != null ? label + ", " + Lands.Name(land) : piece.OwnerLocationController is PresenceTrackNodeController ? Spirits.PresenceAt(piece) : label;
    }

    /// <summary>What the player has set for a decision and not yet submitted, by its activation: gone with it.</summary>
    internal static class Drafts
    {
        private static System.Runtime.CompilerServices.ConditionalWeakTable<Activation, object> _all =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Activation, object>();

        public static T Of<T>(Activation activation) where T : class, new()
        {
            if (_all.TryGetValue(activation, out var found) && found is T draft) return draft;
            _all.Remove(activation);
            draft = new T();
            _all.Add(activation, draft);
            return draft;
        }

        public static void Clear(Activation activation) => _all.Remove(activation);
    }
}
