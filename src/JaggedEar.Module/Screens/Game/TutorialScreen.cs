using System.Collections.Generic;
using System.Linq;
using Handelabra;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Input;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.Text;
using JaggedEar.Core.UI;
using JaggedEar.Module.Interop;
using JaggedEar.Module.Table;
using JaggedEar.Module.UI;

namespace JaggedEar.Module.Screens.Game
{
    /// <summary>
    /// The tutorial's guide. What waits to be read is a button that goes on: at the table it stands where
    /// the decisions do (<see cref="DecisionSection"/>), the rest of the table there to be looked over
    /// behind it. This screen is for before the game proper, while the guide shows the island being
    /// overrun: the lands are the next Tab stop. What only tells the player what to do next is said as it
    /// comes, and stands last in the decision's list to be read again.
    /// </summary>
    internal sealed class TutorialScreen : Screen
    {
        public override string Key => "tutorial";
        public override int Layer => 9;
        public override bool Exclusive => true;
        public override bool IsActive() => Waiting != null && !Live.Running;

        private static TutorialPanel Panel
        {
            get
            {
                var panel = Live.View?.TutorialManager?.TutorialPanel;
                return panel != null && panel.isActiveAndEnabled ? panel : null;
            }
        }

        /// <summary>The guide's words that wait for the player, or null.</summary>
        private static TutorialPopupView Waiting
        {
            get
            {
                var panel = Panel;
                if (panel == null) return null;
                if (Up(panel.ModalPopupPanel)) return panel.ModalPopupPanel;
                return Up(panel.PopupPanel) && panel.PopupPanel.NextButton.gameObject.activeSelf ? panel.PopupPanel : null;
            }
        }

        private static bool Up(TutorialPopupView view) => view != null && view.isActiveAndEnabled && view._shouldBeShown;

        // The words last let through: the guide speaks of what has just happened, so new ones wait until
        // that has been told.
        private static string _ready;

        private static string Raw => Waiting != null ? Waiting.Label.text : Panel != null && Up(Panel.PopupPanel) ? Panel.PopupPanel.Label.text : null;
        private static bool Ready => Raw != null && Raw == _ready;

        /// <summary>Whether the guide has words to be read before anything can be done: the game refuses
        /// every choice until then. True too in the moment between one of its popups and the next, and
        /// while its words wait for what happened to be told.</summary>
        public static bool Holds => Waiting != null || (Raw != null ? !Ready : Panel != null && Panel._thingsToShow.Any());

        /// <summary>The words that wait, as a control, or null.</summary>
        public static ControlId GuideId => Waiting == null || !Ready ? null : ControlId.Structural("tutorial:" + Waiting.Label.text);

        public static void Guide(GraphBuilder b) => b.AddItem(GuideId, GameNodes.Button(() => Panel == null ? null : Words(Panel), Next));

        /// <summary>What the guide asks the player to do now, or null.</summary>
        public static string Instruction => Waiting == null && Ready ? Words(Panel) : null;

        // The lands it lights up are named: the words say only "the highlighted Mountain".
        private static string Words(TutorialPanel panel)
        {
            var popup = panel._showingPopup;
            string text = Text(popup?.Text ?? (Up(panel.ModalPopupPanel) ? panel.ModalPopupPanel : panel.PopupPanel).Label.Content());
            var lands = new List<string>();
            foreach (string id in popup?.HighlightLands ?? Enumerable.Empty<string>())
                lands.AddRange(panel.GameViewController.FindLandViews(id).Select(v => v.Location).OfType<Handelabra.SpiritIsland.Engine.Controller.IslandLocationController>().Select(Lands.Name));
            foreach (string id in popup?.HighlightPieces ?? Enumerable.Empty<string>())
                lands.AddRange(panel.GameViewController.FindPieceViews(id).Select(v => v.Piece).Where(p => p?.NativeOwnerIslandLocation != null)
                    .Select(p => Pieces.Name(p) + ", " + Lands.Name(p.NativeOwnerIslandLocation)));
            return lands.Count == 0 ? text : text + " " + Strings.F("tutorial.shown", string.Join("; ", lands.Distinct()));
        }

        public static string Text(string raw) => Icons.Words(TutorialText.Words(raw, key => InputManager.Find(key)?.BindingsDisplay ?? key));

        public override void Build(GraphBuilder b)
        {
            if (GuideId == null) return;
            b.BeginStop("guide");
            Guide(b);
            b.BeginStop("island").PushContext(Strings.Get("game.map"));
            foreach (var land in Lands.All()) b.AddItem(ControlId.Structural("tutorial:land:" + land.Identifier), Nodes.Of(land));
            b.PopContext();
        }

        private static void Next()
        {
            var panel = Panel;
            if (panel == null) return;
            if (Up(panel.ModalPopupPanel)) panel.ModalPopupClicked();
            else panel.NextPopupClicked();
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.game.menu"), _ => FocusMode.PressBack());
        }

        // ---- the table's side ----

        private static string _said, _open;

        /// <summary>Per frame at the table: say a new instruction, and tell the guide of what the player has
        /// gone to look at, where it waits for a panel of the game's to be opened and closed.</summary>
        public static void Tick(bool settled)
        {
            if (settled && Raw != null) _ready = Raw;
            string now = Instruction;
            // Put away and up again round a choice's second step, it is the same instruction still.
            if (now != null && now != _said) Speech.Say(now);
            _said = now ?? _said;
            if (Panel == null || !Panel.TutorialManager.IsTutorialEnabled) { _open = null; return; }
            string at = Navigation.FocusedNode?.Id.StructuralKey?.ToString() ?? "";
            string open = at.StartsWith("cards.discard:") ? "Discard" : at == "invaders:fear" ? "Fear" : null;
            if (open == _open) return;
            if (_open != null) TutorialManager.MarkInterfaceUsed("Close" + _open);
            if (open != null) TutorialManager.MarkInterfaceUsed("Open" + open);
            _open = open;
        }
    }
}
