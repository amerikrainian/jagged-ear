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
    /// The fallback under every other screen: whatever the game shows that no screen of ours reads, as
    /// one list of its texts and widgets in reading order (<see cref="WidgetWalk"/>). A place players
    /// reach often deserves a screen of its own instead.
    /// </summary>
    public sealed class GenericScreen : Screen
    {
        private const float Interval = 0.3f;

        private List<Component> _found = new List<Component>();
        private float _next;

        public override string Key => "generic";
        public override int Layer => -10;
        // A game being laid out or put back (loading, an undo), or the menu still drawing itself, is no screen: its widgets are not in place.
        public override bool IsActive()
            => Interop.Views.Get<Handelabra.SpiritIsland.View.LoadingViewController>() == null
                && Interop.Views.Get<Handelabra.SpiritIsland.View.MainMenuViewController>()?.BlockingPanel.activeInHierarchy != true
                && (Interop.Live.View == null || Interop.Live.Running || UnityEngine.SceneManagement.SceneManager.sceneCount > 1);

        public override void OnFocus()
        {
            _next = 0f;
            base.OnFocus();
        }

        public override void Build(GraphBuilder b)
        {
            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + Interval;
                _found = WidgetWalk.Reachable();
            }
            foreach (var c in _found)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                b.AddItem(ControlId.Structural("generic:" + c.GetInstanceID()), WidgetNodes.For(c));
            }
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => FocusMode.PressBack());
        }
    }
}
