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
using JaggedEar.Module.UI;

namespace JaggedEar.Module.Decisions
{
    /// <summary>
    /// Some of many pieces, as rows of those alike in one land: Right takes one more of a row, Left one
    /// fewer, Enter one (all of a choice of one), Backspace none. Finish submits them together. The game
    /// submits by itself as the last piece is clicked; in a list that would cut the player off mid-row.
    /// </summary>
    internal abstract class PiecesDecision : Decision
    {
        protected sealed class Draft { public readonly HashSet<PieceController> Taken = new HashSet<PieceController>(); }

        protected HashSet<PieceController> Taken => Drafts.Of<Draft>(Activation).Taken;

        protected abstract IEnumerable<PieceController> Pool { get; }
        protected abstract int? Min { get; }
        protected abstract int? Max { get; }
        protected abstract string FinishLabel { get; }
        protected virtual bool CanTake(PieceController piece) => true;
        /// <summary>Whether these may go together as they are.</summary>
        protected virtual bool Fits(ICollection<PieceController> taken) => true;

        protected int Most => Math.Min(Max ?? int.MaxValue, Allowed(Pool).Count());
        private int Limit => Math.Min(Max ?? int.MaxValue, Pool.Count()); // the tutorial aside
        private int Least => WantsAll ? Most : Math.Min(Min ?? 0, Pool.Count());

        public override IEnumerable<Choice> Choices()
        {
            foreach (var land in Allowed(Pool).GroupBy(p => p.NativeOwnerIslandLocation).OrderBy(g => Lands.All().IndexOf(g.Key)))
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
                        State = () => Count(g) == 0 ? null : g.Pieces.Count == 1 ? Strings.StateSelected : Strings.F("choice.chosen", Count(g)),
                        StateFirst = true,
                        Take = () => Enter(g),
                        Adjust = (sign, large) => Change(g, sign),
                        Clear = () => { foreach (var p in g.Pieces) Taken.Remove(p); },
                    };
                }
            foreach (var blocked in Blocked(Pool, placed: true)) yield return blocked;
        }

        private int Count(PieceGroup g) => g.Pieces.Count(Taken.Contains);

        private void Enter(PieceGroup g)
        {
            if (Most == 1 && (Min ?? 0) <= 1)
            {
                Taken.Clear();
                Taken.Add(g.Pieces[0]);
                Finish();
                return;
            }
            if (Count(g) == g.Pieces.Count) foreach (var p in g.Pieces) Taken.Remove(p);
            else Change(g, 1);
        }

        private void Change(PieceGroup g, int sign)
        {
            if (sign < 0)
            {
                var last = g.Pieces.LastOrDefault(Taken.Contains);
                if (last != null) Taken.Remove(last);
                return;
            }
            var next = g.Pieces.FirstOrDefault(p => !Taken.Contains(p));
            if (next == null) return;
            // One alone: the choice moves to this piece.
            if (Most == 1) Taken.Clear();
            if (Taken.Count >= Most || !CanTake(next)) { Later.Frames(1, () => Core.Speech.Say(Strings.F("decision.full", Most)), "limit"); return; }
            Taken.Add(next);
        }

        private void Finish()
        {
            var taken = Taken.ToArray();
            Drafts.Clear(Activation);
            Submit((object[])taken);
        }

        public override IEnumerable<Choice> Buttons()
        {
            yield return Choice.Button("finish", () => Strings.F("decision.finish_count", FinishLabel, Taken.Count, Limit), Finish,
                () => Taken.Count >= Least && Taken.Count <= Most && (Taken.Count == 0 || Fits(Taken)));
            foreach (var button in base.Buttons()) yield return button;
        }
    }

    internal sealed class GatherDecision : PiecesDecision
    {
        private GatherPiecesActivation A => (GatherPiecesActivation)Activation;

        protected override IEnumerable<PieceController> Pool => A.PieceChoices;
        protected override int? Min => A.MinNumberOfPiecesToGather;
        protected override int? Max => A.MaxNumberOfPiecesToGather * (A.AllowSacredSites ? 2 : 1);
        protected override string FinishLabel => Strings.Get("decision.gather");
        protected override bool CanTake(PieceController piece) => A.GetPiecesAllowedToBeGathered(Taken.ToList()).Contains(piece);
        protected override bool Fits(ICollection<PieceController> taken) => !A.MaxNumberOfLandsToGatherFrom.HasValue || A.ArePiecesAllowedToBeGathered(taken);

        public override string Prompt => Limits(Strings.F("decision.gather_into", Kinds(Pool), Lands.Name(A.IslandLocationToGatherInto)), Min, Max);

        internal static string Kinds(IEnumerable<PieceController> pieces)
            => string.Join(", ", Pieces.Groups(pieces).Select(g => g.Noun).Distinct().Select(n => Strings.Has("piece." + n + ".many") ? Strings.Get("piece." + n + ".many") : Strings.Has("piece." + n) ? Strings.Get("piece." + n) : n));

        internal static string Limits(string what, int? min, int? max)
        {
            if (max == null) return what;
            return min == max ? Strings.F("decision.exactly", what, max) : (min ?? 0) == 0 ? Strings.F("decision.up_to", what, max) : Strings.F("decision.between", what, min, max);
        }
    }

    internal sealed class SelectPiecesDecision : PiecesDecision
    {
        private SelectPiecesActivation A => (SelectPiecesActivation)Activation;

        protected override IEnumerable<PieceController> Pool => A.PieceChoices;
        protected override int? Min => A.MinNumberOfPieces;
        protected override int? Max => A.MaxNumberOfPieces;
        protected override string FinishLabel => Icons.Words(((SelectPiecesActivationView)View).GetButtonText(A, Taken.Count));
        public override string Prompt => GatherDecision.Limits(base.Prompt, Min, Max);
    }

    /// <summary>
    /// Pieces to push out of a land, each with its own destination: Right and Left turn a row through the
    /// lands it can go to, Enter lists them, Backspace leaves it where it is. A row of several alike goes
    /// one by one: each piece given a land becomes a row of its own.
    /// </summary>
    internal sealed class PushDecision : Decision
    {
        private sealed class Draft { public readonly Dictionary<PieceController, LocationController> To = new Dictionary<PieceController, LocationController>(); }

        private PushPiecesActivation A => (PushPiecesActivation)Activation;
        private Dictionary<PieceController, LocationController> To => Drafts.Of<Draft>(Activation).To;
        private int Most => Math.Min(A.MaxNumberOfPiecesToPush ?? int.MaxValue, Allowed(A.PieceChoices).Count());
        private int Limit => Math.Min(A.MaxNumberOfPiecesToPush ?? int.MaxValue, A.PieceChoices.Count()); // the tutorial aside
        private int Least => WantsAll ? Most : Math.Min(A.MinNumberOfPiecesToPush ?? 0, A.PieceChoices.Count());

        public override string Prompt => GatherDecision.Limits(
            Strings.F("decision.push_from", GatherDecision.Kinds(A.PieceChoices), Lands.Name(A.IslandLocationToPushFrom)), A.MinNumberOfPiecesToPush, A.MaxNumberOfPiecesToPush);

        public override IEnumerable<Choice> Choices()
        {
            foreach (var alike in Pieces.Groups(Allowed(A.PieceChoices)))
            {
                foreach (var piece in alike.Pieces.Where(To.ContainsKey))
                {
                    var p = piece;
                    yield return Row(p, () => Pieces.Name(p));
                }
                var rest = alike.Pieces.Where(p => !To.ContainsKey(p)).ToList();
                if (rest.Count > 0) yield return Row(rest[0], () => Pieces.Counted(rest.Count, alike.Noun, alike.State));
            }
            foreach (var blocked in Blocked(A.PieceChoices, placed: false)) yield return blocked;
        }

        private Choice Row(PieceController p, System.Func<string> label) => new Choice
        {
            Id = p.Identifier, Subject = p, Label = label, State = () => To.TryGetValue(p, out var land) ? Strings.F("push.to", Nodes.Name(land)) : null,
            Take = () => Pick(p), Adjust = (sign, large) => Turn(p, sign), Clear = () => To.Remove(p),
        };

        private List<IslandLocationController> Destinations(PieceController piece)
            => Reachable(piece).Where(l => AllowsDestination(l.Identifier)).ToList();

        // Where the rules let it go, the tutorial aside.
        private List<IslandLocationController> Reachable(PieceController piece)
        {
            var others = To.Where(kv => kv.Key != piece).ToDictionary(kv => kv.Key, kv => kv.Value);
            if (Most == 1) others.Clear();
            if (others.Count >= Most) return new List<IslandLocationController>();
            return A.PushDestinationChoices.DistinctAndExpandCombinedLands()
                .Where(l => A.IsLandAllowedForPiece(piece, l, others)).ToList();
        }

        // With one to push, another piece sent takes its place.
        private void Send(PieceController piece, LocationController land)
        {
            if (Most == 1) To.Clear();
            To[piece] = land;
        }

        // After what the key itself says.
        private void Full() => Later.Frames(1, () => Core.Speech.Say(Strings.F("decision.full", Most)), "limit");

        private void Turn(PieceController piece, int sign)
        {
            var lands = Destinations(piece);
            if (lands.Count == 0) { Full(); return; }
            int at = To.TryGetValue(piece, out var now) ? lands.IndexOf(now as IslandLocationController) : -1;
            // One stop of the turn is "stays here".
            int next = at + sign;
            if (at < 0) next = sign > 0 ? 0 : lands.Count - 1;
            if (next < 0 || next >= lands.Count) To.Remove(piece);
            else Send(piece, lands[next]);
        }

        private void Pick(PieceController piece)
        {
            var lands = Destinations(piece);
            if (lands.Count == 0) { Full(); return; }
            bool at_once = Most == 1 && (A.MinNumberOfPiecesToPush ?? 0) <= 1;
            var options = lands.Select(l => new ChoiceOption(Table.Readouts.Land.Line(Lands.Facts(l)), () =>
            {
                Send(piece, l);
                if (at_once) Finish();
            })).ToList();
            options.AddRange(Reachable(piece).Where(l => !AllowsDestination(l.Identifier))
                .Select(l => new ChoiceOption(Table.Readouts.Land.Line(Lands.Facts(l)), null) { Unavailable = true }));
            ChoiceSubmenuScreen.Open(Strings.F("push.where", Pieces.Name(piece)), options);
        }

        private void Finish()
        {
            var to = new Dictionary<PieceController, LocationController>(To);
            Drafts.Clear(Activation);
            Submit(to);
        }

        public override IEnumerable<Choice> Buttons()
        {
            yield return Choice.Button("finish", () => Strings.F("decision.finish_count", Strings.Get("decision.push"), To.Count, Limit), Finish,
                () => To.Count >= Least && To.Count <= Most);
            foreach (var button in base.Buttons()) yield return button;
        }
    }

    /// <summary>
    /// Damage over the pieces in its reach: Right puts one on a row, Left takes one off, Enter all it
    /// takes to destroy the next piece, Backspace takes it all off. A row of several alike fills one
    /// piece after another. The piece rules (badlands, per-land limits) are the engine's own.
    /// </summary>
    internal sealed class DamageDecision : Decision
    {
        private DealDamageActivation A => (DealDamageActivation)Activation;
        private Dictionary<DamageTargetController, int> Dealt => ((DealDamageActivationView)View)._selectedDistribution;
        private int Total => Dealt.Values.Sum();

        public override string Prompt
        {
            get
            {
                string where = A.TargetIslandLocation != null ? Lands.Name(A.TargetIslandLocation) : null;
                string what = where != null ? Strings.F("damage.in", A.DamageAmount, where) : Strings.F("damage.deal", A.DamageAmount);
                return A.MinimumDamageAmount.HasValue && A.MinimumDamageAmount < A.DamageAmount ? Strings.F("damage.at_least", what, A.MinimumDamageAmount) : what;
            }
        }

        public override IEnumerable<Choice> Choices()
        {
            var targets = A.DamageTargets.OfType<PieceController>().Where(p => Allows(p.Identifier)).ToList();
            foreach (var land in targets.GroupBy(p => p.NativeOwnerIslandLocation))
                foreach (var group in Pieces.Groups(land))
                {
                    var g = group;
                    yield return new Choice
                    {
                        Id = g.Pieces[0].Identifier,
                        Subject = g.Pieces[0],
                        Land = land.Key,
                        Label = () => A.TargetIslandLocation == null ? At(g.Label, land.Key, g.Pieces[0]) : g.Label,
                        State = () => State(g),
                        Take = () => Fill(g),
                        Adjust = (sign, large) => { if (sign > 0) Add(g); else Remove(g); },
                        Clear = () => { foreach (var t in Targets(g)) Dealt.Remove(t); },
                    };
                }
            foreach (var blocked in Blocked(A.DamageTargets.OfType<PieceController>(), placed: A.TargetIslandLocation == null, state: State)) yield return blocked;
        }

        private static IEnumerable<DamageTargetController> Targets(PieceGroup g) => g.Pieces.OfType<DamageTargetController>();

        private int On(DamageTargetController t) => A.GetTotalAssignedDamage(t, Dealt);

        private string State(PieceGroup g)
        {
            int dealt = Targets(g).Sum(On);
            int health = g.Pieces[0] is IslandPieceController one ? one.GetCurrentHealth(false, A.IgnoreHealthBonuses) : 0;
            int destroyed = Targets(g).Count(t => On(t) >= t.GetCurrentHealth(false, A.IgnoreHealthBonuses));
            // What is still to deal is on the button that ends it ("1 of 2").
            if (dealt == 0) return Strings.F("damage.health", health);
            return destroyed > 0 ? Strings.F("damage.destroys", dealt, destroyed) : Strings.F("damage.on", dealt);
        }

        private bool Add(PieceGroup g)
        {
            // The piece already hurt first, so a row is filled one piece at a time.
            var next = Targets(g).Where(t => A.IsTargetViableForDamage(t, Dealt)).OrderByDescending(On).FirstOrDefault();
            if (next == null) return false;
            Dealt.TryGetValue(next, out int now);
            Dealt[next] = now + 1;
            return true;
        }

        private void Remove(PieceGroup g)
        {
            var last = Targets(g).Where(t => Dealt.TryGetValue(t, out int n) && n > 0).OrderBy(On).FirstOrDefault();
            if (last == null) return;
            if (--Dealt[last] == 0) Dealt.Remove(last);
        }

        private void Fill(PieceGroup g)
        {
            int before = Destroyed(g);
            while (Destroyed(g) == before && Add(g)) { }
        }

        private int Destroyed(PieceGroup g) => Targets(g).Count(t => On(t) >= t.GetCurrentHealth(false, A.IgnoreHealthBonuses));

        private bool Ready => Total == A.DamageAmount || !A.GetViableDamageTargets(Dealt).Any() || (A.MinimumDamageAmount.HasValue && Total >= A.MinimumDamageAmount);

        public override IEnumerable<Choice> Buttons()
        {
            yield return Choice.Button("finish", () => Strings.F("decision.finish_count", Strings.Get("decision.damage"), Total, A.DamageAmount),
                () => ((DealDamageActivationView)View).IntendIfReady(A, Allow, true), () => Ready);
            foreach (var button in base.Buttons()) yield return button;
        }
    }

    /// <summary>Lands to count as next to each other: Enter turns one on or off.</summary>
    internal sealed class AdjacencyDecision : Decision
    {
        private SetAdjacencyActivation A => (SetAdjacencyActivation)Activation;
        private SetAdjacencyActivationView V => (SetAdjacencyActivationView)View;

        public override IEnumerable<Choice> Choices()
        {
            foreach (var view in V.GetToggleLandViews(A))
            {
                var v = view;
                var choice = Choice.Of(v.Location, () => V.ClickedLand(A, v),
                    () => V._selectedLands.Contains(v.Location as LandController) ? Strings.StateSelected : null);
                choice.StateFirst = choice.Toggles = true;
                yield return choice;
            }
        }

        public override IEnumerable<Choice> Buttons()
        {
            if (V.FinishedButton.gameObject.activeSelf)
                yield return Choice.Button("finish", () => Strings.Get("decision.finish"), () => V.FinishedButton.Button.onClick.Invoke());
            foreach (var button in base.Buttons()) yield return button;
        }
    }
}
