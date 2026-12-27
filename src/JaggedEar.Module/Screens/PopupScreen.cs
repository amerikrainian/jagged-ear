using System.Collections.Generic;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.UI;
using UnityEngine;
using Screen = JaggedEar.Core.Screens.Screen;

namespace JaggedEar.Module.Screens
{
    /// <summary>
    /// A popup of the game's over one of its screens: its texts and widgets as one list, landing on the
    /// first text, so the question is heard and the answers follow. Escape is the game's.
    /// </summary>
    public abstract class PopupScreen : Screen
    {
        public override int Layer => 10;
        public override bool Exclusive => true;
        public override bool IsActive() => Popup() != null;

        /// <summary>The popup that is up, or null.</summary>
        protected abstract GameObject Popup();

        public override void Build(GraphBuilder b)
        {
            b.PushContext(null, Strings.RoleDialog);
            foreach (var c in WidgetWalk.In(Popup()))
                b.AddItem(ControlId.Structural("popup:" + c.GetInstanceID()), Node(c));
            b.PopContext();
        }

        /// <summary>The node of one of its widgets.</summary>
        protected virtual NodeVtable Node(Component c) => WidgetNodes.For(c);

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => FocusMode.PressBack());
        }
    }
}
