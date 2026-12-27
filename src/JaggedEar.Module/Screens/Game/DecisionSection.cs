using System.Collections.Generic;
using System.Linq;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Decisions;

namespace JaggedEar.Module.Screens.Game
{
    /// <summary>
    /// What the game waits for, one Tab stop: each open decision under its prompt, those asking the same
    /// thing together (a card to play is a decision per card), then the way on. Alt+Up and Alt+Down go
    /// between prompts. A question newly put takes the focus.
    /// </summary>
    internal sealed class DecisionSection : ScreenSection
    {
        public const string Stop = "decision";

        private string _first; // the decision that last headed the list
        private string _settling; // the question that last took the focus

        public override void Build(GraphBuilder b)
        {
            var open = Open.All();
            b.BeginStop(Stop).PushContext(Strings.Get("game.decision"), positions: false);
            bool any = false;
            foreach (var asked in open.Where(d => !(d is ContinueDecision)).GroupBy(d => d.Prompt ?? ""))
            {
                b.SetRegion(asked.Key);
                b.PushContext(asked.Key);
                foreach (var decision in asked)
                    foreach (var choice in decision.Choices())
                    {
                        any = true;
                        b.AddItem(Id(decision, choice), choice.Node());
                    }
                foreach (var decision in asked) any |= Buttons(b, decision);
                b.PopContext();
            }
            b.SetRegion("continue");
            foreach (var decision in open.OfType<ContinueDecision>()) any |= Buttons(b, decision);
            if (!any) b.AddItem(ControlId.Structural("choice:none"), UI.GameNodes.Text(() => Interop.Live.Gc?.StateController?.Title));
            b.PopContext();
        }

        private static bool Buttons(GraphBuilder b, Decision decision)
        {
            bool any = false;
            foreach (var button in decision.Buttons())
            {
                var vt = button.Node();
                vt.ControlType = ControlTypes.Button;
                b.AddItem(ControlId.Structural("choice:" + decision.Key + ":button:" + button.Id), vt);
                any = true;
            }
            return any;
        }

        public override void OnUpdate()
        {
            var open = Open.All();
            Rise(open.FirstOrDefault());
            var first = open.FirstOrDefault(d => d.Rank == 0);
            if (first?.Key == _settling) return;
            _settling = first?.Key;
            if (first == null) return;
            // On the island, what is answered by a land is answered there: say it and leave the cursor.
            var choice = first.Choices().FirstOrDefault();
            if (MapSection.Focused && choice?.Land != null) { Core.Speech.Say(first.Prompt); return; }
            if (choice != null) Navigation.FocusNode(Id(first, choice));
            else Navigation.FocusStop(Stop);
        }

        // Play has moved on (cards to play after growth) while the focus was left on what can be taken
        // back, that being all there was for a moment: to the new things to do.
        private void Rise(Decision top)
        {
            if (top?.Key == _first) return;
            _first = top?.Key;
            if (top == null || top.Rank == 0 || top.Rank >= 4 || !Equals(Navigation.FocusedStopKey, Stop)) return;
            string at = Navigation.FocusedNode?.Id.StructuralKey?.ToString() ?? "";
            if (!at.StartsWith("choice:none") && !Open.All().Any(d => d.Rank >= 4 && at.StartsWith("choice:" + d.Key + ":"))) return;
            var choice = top.Choices().FirstOrDefault();
            if (choice != null) Navigation.FocusNode(Id(top, choice));
        }

        /// <summary>To the first thing asked, wherever in the list the player last was; from within the
        /// first question, it is read again.</summary>
        public static void Jump()
        {
            var first = Open.All().FirstOrDefault();
            var choice = first?.Choices().Concat(first.Buttons()).FirstOrDefault();
            if (choice == null || first is ContinueDecision || !Navigation.MoveTo(Id(first, choice))) Navigation.JumpToStop(Stop);
        }

        private static ControlId Id(Decision decision, Choice choice) => ControlId.Structural("choice:" + decision.Key + ":" + choice.Id);

        public override IEnumerable<ElementAction> GetActions()
        {
            if (Aim.Current != null) yield return new ElementAction(ActionIds.Back, Strings.Get("decision.cancel"), _ =>
            {
                Aim.Cancel();
                Core.Speech.Say(Strings.Get("decision.cancelled"), interrupt: true);
                Navigation.FocusStop(Stop);
            });
        }

        public override void OnPop()
        {
            _settling = null;
            Aim.Drop();
        }
    }
}
