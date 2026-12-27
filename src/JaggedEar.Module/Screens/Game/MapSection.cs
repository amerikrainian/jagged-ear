using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Map;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Decisions;
using JaggedEar.Module.Interop;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Screens.Game
{
    /// <summary>A screen with the island on it, which the map's keys act on.</summary>
    internal interface IMapScreen
    {
        MapSection Map { get; }
        Scanner Scanner { get; }
    }

    /// <summary>
    /// The island, one Tab stop: the land in focus is the cursor. Q W E A D Z X C step to the neighbour
    /// lying that way as drawn (the arrows the four main ways), a list opening where several do; Backspace
    /// goes back the way the player came, jumps and all. Enter takes the choice a decision has for the
    /// land. The scanner's keys go through lands by what is in them (<see cref="Scanner"/>).
    /// </summary>
    internal sealed class MapSection : ScreenSection
    {
        public const string Stop = "map";

        private readonly List<string> _trail = new List<string>();
        private readonly Func<List<IslandLocationController>> _lands;

        /// <summary>The island of the game under way, or the lands given.</summary>
        public MapSection(Func<List<IslandLocationController>> lands = null) => _lands = lands;

        /// <summary>The lands there are to go over.</summary>
        public List<IslandLocationController> All() => _lands == null ? Lands.All() : _lands();

        public static bool Focused => Equals(Navigation.FocusedStopKey, Stop);

        public static ControlId Id(IslandLocationController land) => ControlId.Structural("map:" + land.Identifier);

        /// <summary>The land under the cursor, or null off the map.</summary>
        public static IslandLocationController Here
            => Navigation.FocusedNode?.Vtable.Subject?.Invoke() as IslandLocationController;

        public override void Build(GraphBuilder b)
        {
            b.BeginStop(Stop).PushContext(Strings.Get("game.map"), positions: false);
            foreach (var land in All())
            {
                var l = land;
                var vt = _lands == null ? Nodes.Of(l, () => Mark(l)) : Nodes.Of(l);
                if (_lands == null) vt.OnActivate = () => Act(l);
                b.AddNode(Id(l), vt);
            }
            b.PopContext();
        }

        // Why the land is singled out: a choice lies there.
        private static string Mark(IslandLocationController land)
            => Open.In(land).Count > 0 ? Strings.Get("land.target") : null;

        private static void Act(IslandLocationController land)
        {
            var choices = Open.In(land);
            if (choices.Count == 0) { Speech.Say(Strings.Get("land.nothing"), interrupt: true); return; }
            if (choices.Count == 1 && choices[0].Subject == land) { choices[0].Take(); return; }
            // Pieces to choose among: each by its words, one taken at a time.
            ChoiceSubmenuScreen.Open(Lands.Name(land), choices.Select(c => new ChoiceOption(
                c.Label != null ? c.Label() : Nodes.Name(c.Subject), c.Take, c.State?.Invoke())).ToList());
        }

        // ---- moving ----

        public override IEnumerable<ElementAction> GetActions()
        {
            if (!Focused) yield break;
            yield return new ElementAction(UiActions.Up, null, _ => Step(0));
            yield return new ElementAction(UiActions.Right, null, _ => Step(2));
            yield return new ElementAction(UiActions.Down, null, _ => Step(4));
            yield return new ElementAction(UiActions.Left, null, _ => Step(6));
            yield return new ElementAction(UiActions.Home, null, _ => Edge(first: true));
            yield return new ElementAction(UiActions.End, null, _ => Edge(first: false));
        }

        /// <summary>One of the eight ways, 0 to 7 clockwise from north.</summary>
        public void Step(int way)
        {
            var here = Here;
            if (here == null) return;
            var there = Lands.Neighbours(here).Where(l => Lands.Way(here, l) == way).ToList();
            if (there.Count == 0) return;
            if (there.Count == 1) { Go(there[0]); return; }
            ChoiceSubmenuScreen.Open(Lands.WayName(way), there.Select(l => new ChoiceOption(Table.Readouts.Land.Line(Lands.Facts(l)), () => Go(l))).ToList());
        }

        private void Edge(bool first)
        {
            var all = All();
            if (all.Count > 0) Go(first ? all.First() : all.Last());
        }

        /// <summary>The land with this number on the cursor's board.</summary>
        public void Number(int number)
        {
            var board = (Here as LandController)?.NativeOwnerBoard;
            var land = All().OfType<LandController>().FirstOrDefault(l => l.NativeLandNumber == number && (board == null || l.NativeOwnerBoard == board));
            if (land != null) Go(land);
        }

        /// <summary>The same land of the next or previous board.</summary>
        public void Board(int step)
        {
            if (!(Here is LandController here)) return;
            var boards = All().OfType<LandController>().Select(l => l.NativeOwnerBoard).Distinct().ToList();
            if (boards.Count < 2) return;
            var next = boards[(boards.IndexOf(here.NativeOwnerBoard) + step + boards.Count) % boards.Count];
            var land = All().OfType<LandController>().FirstOrDefault(l => l.NativeOwnerBoard == next && l.NativeLandNumber == here.NativeLandNumber);
            if (land != null) Go(land);
        }

        public void Go(IslandLocationController land)
        {
            var here = Here;
            if (here != null && !here.Equals(land)) _trail.Add(here.Identifier);
            Land(land);
        }

        private static void Land(IslandLocationController land)
        {
            if (!Navigation.MoveTo(Id(land))) Navigation.FocusNode(Id(land));
        }

        public void Back()
        {
            while (_trail.Count > 0)
            {
                string id = _trail[_trail.Count - 1];
                _trail.RemoveAt(_trail.Count - 1);
                var land = All().FirstOrDefault(l => l.Identifier == id);
                if (land == null) continue; // gone from the island since
                Land(land);
                return;
            }
        }

        public void Around()
        {
            if (Here != null) Speech.Say(Lands.Around(Here), interrupt: true);
        }

        /// <summary>Mark the land as the player sees fit: the game's planning markers.</summary>
        public void Marker()
        {
            var here = Here;
            if (here == null || _lands != null) return;
            var options = new List<ChoiceOption> { new ChoiceOption(Strings.Get("marker.none"), () => Set(here, null)) };
            foreach (LandIndicator kind in Enum.GetValues(typeof(LandIndicator)))
            {
                var k = kind;
                options.Add(new ChoiceOption(Strings.Get("marker." + k.ToString().ToLowerInvariant()), () => Set(here, k)));
            }
            ChoiceSubmenuScreen.Open(Strings.F("marker.title", Lands.Name(here)), options, here.PlanningIndicator.HasValue ? (int)here.PlanningIndicator.Value + 1 : 0);
        }

        private static void Set(IslandLocationController land, LandIndicator? kind)
        {
            land.SetPlanningIndicator(kind);
            foreach (var view in Live.View.FindLandViews(land)) view.SetPlanningIndicator(kind, true);
        }

        public override void OnPop() => _trail.Clear();
    }
}
