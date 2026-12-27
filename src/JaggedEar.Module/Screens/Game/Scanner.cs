using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core;
using JaggedEar.Core.Map;
using JaggedEar.Core.Strings;
using JaggedEar.Module.Decisions;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Screens.Game
{
    /// <summary>The island by what is in it (Wildermouth's scanner): Ctrl with the brackets turns through
    /// the categories that hold any land, the brackets step through the one in hand, nearest first. With
    /// auto-snap off a step says the land and which way it lies, and Backslash goes there.</summary>
    internal sealed class Scanner
    {
        private static readonly string[] Categories =
        {
            "targets", "ravage", "build", "invaders", "cities", "towns", "explorers", "dahan", "presence", "sacred_sites", "blight", "tokens", "scenario", "markers",
        };

        private readonly MapSection _map;
        private readonly PointCycle<IslandLocationController> _points;

        public Scanner(MapSection map)
        {
            _map = map;
            _points = new PointCycle<IslandLocationController>(() => Categories, In, (a, b) => Lands.Distance(a, b));
        }

        private static bool Snap
        {
            get => ModuleMain.Host.Settings.Store.GetBool("map.snap", true);
            set => ModuleMain.Host.Settings.Store.SetBool("map.snap", value);
        }

        private IEnumerable<IslandLocationController> In(string category)
        {
            var lands = _map.All();
            switch (category)
            {
                case "targets": return lands.Where(l => Open.In(l).Count > 0);
                case "ravage": return lands.Where(l => Coming(l, InvaderActionType.Ravage));
                case "build": return lands.Where(l => Coming(l, InvaderActionType.Build));
                case "invaders": return lands.Where(l => l.PieceControllersInPlay.Any(Pieces.IsInvader));
                case "cities": return Holding(lands, "city");
                case "towns": return Holding(lands, "town");
                case "explorers": return Holding(lands, "explorer");
                case "dahan": return Holding(lands, "dahan");
                case "presence": return lands.Where(l => l.PieceControllersInPlay.Any(p => p is PresenceController || p is IncarnaController));
                case "sacred_sites": return lands.Where(l => Interop.Live.Spirits.Any(s => l.HasSacredSiteOfSpirit(null, s)));
                case "blight": return Holding(lands, "blight");
                case "tokens": return lands.Where(l => l.PieceControllersInPlay.Any(p => p is TokenController));
                case "scenario": return lands.Where(l => Lands.Scenario(l) != null);
                case "markers": return lands.Where(l => l.PlanningIndicator.HasValue);
                default: return Enumerable.Empty<IslandLocationController>();
            }
        }

        private static IEnumerable<IslandLocationController> Holding(IEnumerable<IslandLocationController> lands, string noun)
            => lands.Where(l => l.PieceControllersInPlay.Any(p => Pieces.Noun(p) == noun));

        // Soonest first: this turn's while it is still to come, else the next one's.
        private static bool Coming(IslandLocationController land, InvaderActionType action)
            => land is LandController l && l.GameController.StateController != null && l.GameController.WillInvaderActionOccurThisTurnOrNext(action, l, out _) == NextOccurrence.ThisTurn;

        public void Category(int step)
        {
            if (_points.Turn(step)) Speech.Say(Strings.F("scan.category", Strings.Get("scan." + _points.Category), _points.Count), interrupt: true);
        }

        public void Point(int step)
        {
            var here = MapSection.Here;
            if (Snap)
            {
                var to = _points.Step(step, here);
                if (to == null) return;
                if (to.Equals(here)) Core.UI.Navigation.AnnounceCurrent(interrupt: true);
                else _map.Go(to);
                return;
            }
            var seen = _points.Look(step, here);
            if (seen == null) return;
            string line = Table.Readouts.Land.Line(Lands.Facts(seen));
            var way = here == null ? null : Lands.Way(here, seen);
            Speech.Say(way.HasValue && !seen.Equals(here) ? line + ", " + Strings.F("scan.way", Lands.Distance(here, seen), Lands.WayName(way.Value)) : line, interrupt: true);
        }

        public void GoToSeen()
        {
            if (_points.Seen != null) _map.Go(_points.Seen);
        }

        public void ToggleSnap()
        {
            Snap = !Snap;
            Speech.Say(Strings.Get(Snap ? "scan.snap_on" : "scan.snap_off"), interrupt: true);
        }
    }
}
