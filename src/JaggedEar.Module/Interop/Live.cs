using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.View;

namespace JaggedEar.Module.Interop
{
    /// <summary>The game under way: its view controller and its rules, read fresh each time.</summary>
    internal static class Live
    {
        public static GameViewController View => Views.Get<GameViewController>();

        public static GameController Gc => View?.GetGameController();

        /// <summary>Whether a game is on the table and shown (not loading, not reloading for an undo).</summary>
        public static bool Running
        {
            get
            {
                var view = View;
                return view != null && view.GetGameController() != null && view.IslandView != null
                    && view.GetGameController().StateController != null && view.RootCanvasGroup.alpha > 0.5f;
            }
        }

        /// <summary>The spirits in the order the game seats them.</summary>
        public static IEnumerable<SpiritController> Spirits
            => View?.OrderedSpirits ?? Gc?.SpiritControllers ?? Enumerable.Empty<SpiritController>();
    }
}
