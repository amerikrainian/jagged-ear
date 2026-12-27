using System.Collections.Generic;
using Handelabra.SpiritIsland.Engine.Controller;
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
        private float? _idleSince;
        private string _settling; // the question that last took the focus
        private ControlId _guide; // the tutorial's words that last took it

        public override void Build(GraphBuilder b)
        {
            var open = Open.All();
            b.BeginStop(Stop);
            if (TutorialScreen.GuideId != null)
            {
                _idleSince = null;
                TutorialScreen.Guide(b);
                return;
            }
            if (open.Count > 0) b.PushContext(Strings.Get("game.decision"), positions: false);
            bool any = false;
            foreach (var asked in open.GroupBy(d => d.Asks ?? ""))
            {
                b.SetRegion(asked.Key);
                if (asked.Key.Length > 0) b.PushContext(asked.Key);
                foreach (var decision in asked)
                {
                    string row = null;
                    foreach (var choice in decision.Choices())
                    {
                        any = true;
                        if (choice.Row != row)
                        {
                            if (row != null) b.EndRow();
                            row = choice.Row;
                            if (row != null) b.StartRow();
                        }
                        b.AddItem(Id(decision, choice), choice.Node());
                    }
                    if (row != null) b.EndRow();
                }
                foreach (var decision in asked) any |= Buttons(b, decision);
                if (asked.Key.Length > 0) b.PopContext();
            }
            if (any) _idleSince = null;
            else
            {
                if (_idleSince == null || Open.Playing || TutorialScreen.Holds) _idleSince = UnityEngine.Time.unscaledTime;
                Nothing(b, within: open.Count > 0);
            }
            // Said as it came, and here to be read again: last, as what is asked comes first.
            if (TutorialScreen.Instruction != null) b.SetRegion("tutorial").AddItem(ControlId.Structural("guide"), UI.GameNodes.Text(() => TutorialScreen.Instruction));
            if (open.Count > 0) b.PopContext();
        }

        /// <summary>Back at the table from a popup: nothing asked yet is again no news.</summary>
        public void Returned() => _idleSince = null;

        // Between any two choices the game asks nothing for a moment: that is not worth a word, nor is the
        // same question worth asking again after it, so the gap stands under the prompt the player was at.
        private void Nothing(GraphBuilder b, bool within)
        {
            if (UnityEngine.Time.unscaledTime - _idleSince >= 1f)
            {
                b.AddItem(ControlId.Structural("choice:none:idle"), UI.GameNodes.Text(() => Interop.Live.Gc?.StateController?.Title));
                return;
            }
            var at = Navigation.FocusedNode;
            string id = at?.Id.StructuralKey?.ToString() ?? "";
            string asked = at != null && Equals(at.StopKey, Stop) && id.StartsWith("choice:") && id != "choice:none:idle" ? at.RegionKey as string : null;
            if (asked != null) b.SetRegion(asked);
            if (asked != null && !within) b.PushContext(Strings.Get("game.decision"), positions: false);
            if (!string.IsNullOrEmpty(asked)) b.PushContext(asked);
            b.AddItem(ControlId.Structural("choice:none"), UI.GameNodes.Text(() => null));
            if (!string.IsNullOrEmpty(asked)) b.PopContext();
            if (asked != null && !within) b.PopContext();
        }

        private static bool Buttons(GraphBuilder b, Decision decision)
        {
            bool any = false;
            foreach (var button in decision.Buttons())
            {
                var vt = button.Node();
                vt.ControlType = ControlTypes.Button;
                b.AddItem(Id(decision, button, "button:"), vt);
                any = true;
            }
            return any;
        }

        public override void OnUpdate()
        {
            if (Guided()) return;
            var open = Open.All();
            Rise(open.FirstOrDefault());
            Follow(open);
            var first = open.FirstOrDefault(d => d.Rank == 0);
            if (first?.Key == _settling) return;
            _settling = first?.Key;
            if (first == null) return;
            // On the island, what is answered by a land is answered there: say it and leave the cursor.
            var choice = first.Choices().FirstOrDefault(c => !c.Unavailable);
            if (MapSection.Focused && choice?.Land != null) { Core.Speech.Say(first.Asks); return; }
            var to = Top(first);
            if (to != null) Navigation.FocusNode(to);
            else Navigation.FocusStop(Stop);
        }

        // The tutorial's words take the focus as they come, and once read give it to what can be done.
        private bool Guided()
        {
            var guide = TutorialScreen.GuideId;
            if (guide != null)
            {
                if (guide.Equals(_guide)) return true;
                _guide = guide;
                _settling = _first = null;
                if (!guide.Equals(Navigation.FocusedNode?.Id)) Navigation.FocusNode(guide);
                return true;
            }
            if (TutorialScreen.Holds) return true;
            if (_guide == null) return false;
            _guide = null;
            var top = Open.All().FirstOrDefault();
            var to = top == null || top.Rank == 0 ? null : Top(top);
            if (to != null && Equals(Navigation.FocusedStopKey, Stop) && !to.Equals(Navigation.FocusedNode?.Id)) Navigation.FocusNode(to);
            return false;
        }

        // With several spirits, the choice just made leads on to that spirit's next (the growth group's
        // options), not to whatever stood below it in the list, another's.
        private SpiritController _seat;
        private string _at;
        private float _since;

        private void Follow(List<Decision> open)
        {
            string at = Navigation.FocusedNode?.Id.StructuralKey?.ToString() ?? "";
            var here = open.FirstOrDefault(d => at.StartsWith("choice:" + d.Key + ":"));
            if (here != null && (here.Owner == _seat || _at == null))
            {
                _seat = here.Owner;
                _at = here.Key;
                _since = UnityEngine.Time.unscaledTime;
                return;
            }
            if (_at == null || !Equals(Navigation.FocusedStopKey, Stop)) { _at = null; return; }
            // The player walking on to another spirit's choices, theirs still open, is no loss of place.
            bool gone = !open.Any(d => d.Key == _at);
            var next = gone && _seat != null ? open.FirstOrDefault(d => d.Owner == _seat && d.Rank < 4) : null;
            if (next != null && next.Choices().Any(c => !c.Unavailable)) Navigation.FocusNode(Top(next));
            if (!gone || next != null || UnityEngine.Time.unscaledTime - _since > 1.5f) _at = null;
        }

        // Play has moved on (cards to play after growth) while the focus was left on what can be taken
        // back, that being all there was for a moment: to the new things to do.
        private void Rise(Decision top)
        {
            if (top?.Key == _first) return;
            _first = top?.Key;
            if (top == null || top.Rank == 0 || top.Rank >= 5 || !Equals(Navigation.FocusedStopKey, Stop)) return;
            string at = Navigation.FocusedNode?.Id.StructuralKey?.ToString() ?? "";
            if (!at.StartsWith("choice:none") && !Open.All().Any(d => d.Rank >= 5 && at.StartsWith("choice:" + d.Key + ":"))) return;
            var to = Top(top);
            if (to != null) Navigation.FocusNode(to);
        }

        private static ControlId Top(Decision decision)
        {
            var choice = decision.Choices().FirstOrDefault(c => !c.Unavailable);
            if (choice != null) return Id(decision, choice);
            var button = decision.Buttons().FirstOrDefault();
            return button == null ? null : Id(decision, button, "button:");
        }

        /// <summary>To the first thing asked, wherever in the list the player last was; from within the
        /// first question, it is read again.</summary>
        public static void Jump()
        {
            var first = Open.All().FirstOrDefault();
            var to = first == null ? null : Top(first);
            if (to == null || !Navigation.MoveTo(to)) Navigation.JumpToStop(Stop);
        }

        private static ControlId Id(Decision decision, Choice choice, string kind = "") => ControlId.Structural("choice:" + decision.Key + ":" + kind + choice.Id);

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
            _guide = null;
            _first = _at = null;
            Aim.Drop();
        }
    }
}
