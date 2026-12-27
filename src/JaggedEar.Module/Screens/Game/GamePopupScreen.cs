using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Interop;
using JaggedEar.Module.UI;
using UnityEngine;

namespace JaggedEar.Module.Screens.Game
{
    /// <summary>What stands in front of the table: the warnings on ending a phase, a message that waits
    /// to be put away, the question before an undo, the game's menu.</summary>
    internal sealed class GamePopupScreen : PopupScreen
    {
        public override string Key => "game.popup";

        private static GameViewController V => Live.View;

        private static MessagePanel Waiting(MessagePanel panel)
            => panel != null && panel.IsShowingMessage && panel.Panel.gameObject.activeInHierarchy
                && (panel.IsConfirmation || panel.MessageLabel.text.Contains("(click to continue)")) ? panel : null;

        private static MessagePanel Message => V == null ? null : Waiting(V.MessagePanel) ?? Waiting(V.ResolvingActionMessagePanel);

        // A banner across the board that waits: the phase's words and what a click turns up.
        private static StatePanel Banner
        {
            get
            {
                var banner = V?.StatePanel;
                return banner != null && banner.gameObject.activeInHierarchy && V.StatePanelCanvas.overrideSorting && banner.DimmingPanel._shouldBeShown ? banner : null;
            }
        }

        protected override GameObject Popup()
        {
            var view = V;
            if (view == null) return null;
            if (Banner != null) return Banner.gameObject;
            var message = Message;
            if (message != null) return message.Panel.gameObject;
            var all = new List<GameObject> { view.UndoManager.ConfirmationPanel?.gameObject };
            all.AddRange(view.ActivationViewFactory.GetComponentsInChildren<ContinueActivationView>(true).Select(c => c.ConfirmEndPanel));
            var menu = view.MenuPanel;
            if (menu.QuitConfirmPanel != null) all.Add(menu.QuitConfirmPanel);
            if (menu.CanvasGroup.alpha > 0.5f) all.Add(menu.gameObject);
            if (view.QuickPlayInfoPanel != null) all.Add(view.QuickPlayInfoPanel.gameObject);
            return all.FirstOrDefault(p => p != null && p.activeInHierarchy);
        }

        public override void Build(GraphBuilder b)
        {
            var banner = Banner;
            if (banner != null)
            {
                b.AddItem(ControlId.Structural("banner:" + banner.BodyLabel.text), GameNodes.Button(() => BannerText(banner), () => Pass(banner)));
                return;
            }
            var message = Message;
            if (message == null) { base.Build(b); return; }
            if (!message.IsConfirmation)
            {
                b.AddItem(ControlId.Structural("message:" + message.MessageLabel.text), GameNodes.Button(() => message.MessageLabel.Content().Replace("(click to continue)", "").Trim(), () => PutAway(message)));
                return;
            }
            b.PushContext(null, Strings.RoleDialog);
            b.AddItem(ControlId.Structural("message"), GameNodes.Text(() => message.MessageLabel.Content().Replace("(click to continue)", "").Trim()));
            b.AddItem(ControlId.Structural("message:yes"), GameNodes.Button(() => message.ConfirmButtonLabel.Content(), message.ConfirmClicked));
            b.AddItem(ControlId.Structural("message:no"), GameNodes.Button(() => message.CancelButtonLabel.Content(), message.CancelClicked));
            b.PopContext();
        }

        // "The Invaders explore... flip Invader card": the note less the mouse is what Enter does.
        private static string BannerText(StatePanel banner)
        {
            string heading = banner.HeadingLabel.Content(), note = banner.NoteLabel.Content().Trim('(', ')').Replace("click below to ", "").Replace("click to ", "").Replace("tap to ", "");
            return GameNodes.Sentences(heading, banner.BodyLabel.Content(), note);
        }

        private static void Pass(StatePanel banner)
        {
            if (banner.ProceedButton.gameObject.activeInHierarchy) banner.ProceedButton.onClick.Invoke();
            else banner.DimmingPanel.Hide();
        }

        private static void PutAway(MessagePanel message) => message.DimmingPanel.Hide();

        public override IEnumerable<ElementAction> GetActions()
        {
            // Nothing to go back from: Escape is the game's menu, over the banner too.
            if (Banner != null) return base.GetActions();
            var message = Message;
            if (message == null) return base.GetActions();
            return new[] { new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ =>
            {
                if (message.IsConfirmation) message.CancelClicked();
                else PutAway(message);
            }) };
        }
    }
}
