using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using Compass = JaggedEar.Core.Map.Compass;
using JaggedEar.Core.Settings;
using JaggedEar.Core.Strings;
using JaggedEar.Module.Interop;
using UnityEngine;

namespace JaggedEar.Module.Table
{
    /// <summary>The island's lands: their names, what lies in them, what is to happen there, and which way
    /// each lies from another as drawn.</summary>
    internal static class Lands
    {
        /// <summary>Every land in play, oceans with them, board by board in number order.</summary>
        public static List<IslandLocationController> All() => All(Live.Gc);

        /// <summary>The lands of a game, or of the island being put together for one.</summary>
        public static List<IslandLocationController> All(GameController gc)
        {
            if (gc == null) return new List<IslandLocationController>();
            return gc.IslandController.GetWholeIsland().Distinct()
                .OrderBy(l => (l as LandController)?.NativeOwnerBoard?.Identifier ?? "~").ThenBy(l => (l as LandController)?.NativeLandNumber ?? 99).ToList();
        }

        /// <summary>"A5 wetland": with the board letter even when there is one board, as "1 mountain, 1 city" reads as a count.</summary>
        public static string Name(IslandLocationController location)
        {
            if (!(location is LandController land)) return location.Title;
            bool boards = land.GameController.IslandBoardControllersInPlay.Count > 1;
            string board = land.NativeOwnerBoard?.ShortTitle ?? "";
            var types = land.GetLandTypes(null).Distinct().ToList();
            if (land.NativeLandNumber == 0) return boards ? Strings.F("land.ocean_of", board) : Strings.Get("land.ocean");
            string number = string.Join("-", land.LandNumbers.Where(n => n != 0).Distinct());
            string type = types.Count == 0 ? Strings.Get("land.no_type") : string.Join(" ", types.Select(t => Strings.Get("land." + t.ToString().ToLowerInvariant())));
            return board + number + " " + type;
        }

        /// <summary>What a land's readout is made of. <paramref name="mark"/> is why it is singled out
        /// (a target), or null.</summary>
        public static List<Fact> Facts(IslandLocationController land, Func<string> mark = null)
        {
            var facts = new List<Fact>
            {
                new Fact("name", () => Name(land)),
                new Fact("target", mark ?? (() => null)),
                new Fact("scenario", () => Scenario(land)),
                new Fact("invaders", () => Pieces.List(land.PieceControllersInPlay.Where(Pieces.IsInvader)))
                {
                    Short = () => { int n = land.PieceControllersInPlay.Count(Pieces.IsInvader); return n == 0 ? null : n == 1 ? Strings.Get("land.invader") : Strings.F("land.invaders", n); },
                },
                new Fact("dahan", () => Pieces.List(land.PieceControllersInPlay.Where(p => p.IsDahan))),
                new Fact("presence", () => Pieces.List(land.PieceControllersInPlay.Where(p => p is PresenceController || p is IncarnaController))),
                new Fact("sacred_site", () => SacredSite(land)),
                new Fact("blight", () => Pieces.List(land.PieceControllersInPlay.Where(p => p is BlightPieceController))),
                new Fact("tokens", () => Pieces.List(land.PieceControllersInPlay.Where(p => p is TokenController))),
                new Fact("defend", () => Defend(land)),
                new Fact("isolated", () => land.IsIsolated ? Strings.Get("land.isolated") : null),
                new Fact("linked", () => Linked(land)),
                new Fact("ravage", () => Forecast(land, InvaderActionType.Ravage, NextOccurrence.ThisTurn)) { Short = () => Forecast(land, InvaderActionType.Ravage, NextOccurrence.ThisTurn, damageOnly: true) },
                new Fact("build", () => Forecast(land, InvaderActionType.Build, NextOccurrence.ThisTurn)),
                new Fact("marker", () => land.PlanningIndicator.HasValue ? Strings.F("land.marked", Strings.Get("marker." + land.PlanningIndicator.Value.ToString().ToLowerInvariant())) : null),
                new Fact("coastal", () => Coastal(land)),
                new Fact("effects", () => string.Join(". ", Effects(land))),
                new Fact("ravage_later", () => Forecast(land, InvaderActionType.Ravage, NextOccurrence.NextTurn)) { OwnLine = true, Short = () => Forecast(land, InvaderActionType.Ravage, NextOccurrence.NextTurn, damageOnly: true) },
                new Fact("build_later", () => Forecast(land, InvaderActionType.Build, NextOccurrence.NextTurn)) { OwnLine = true },
            };
            return facts;
        }

        /// <summary>A land the scenario singles out, which the game outlines on the board: an inner land of
        /// Guard the Isle's Heart, where a town or city loses the game.</summary>
        public static string Scenario(IslandLocationController land)
        {
            var scenario = land.GameController.ScenarioController;
            if (scenario?.ScenarioLands == null || !(land is LandController l) || !scenario.ScenarioLands.Contains(l)) return null;
            return Strings.Get(scenario is Handelabra.SpiritIsland.Engine.Controller.Scenarios.GuardTheIslesHeartScenarioController ? "land.inner" : "land.scenario");
        }

        private static string SacredSite(IslandLocationController land)
        {
            var spirits = Live.Spirits.Where(s => land.HasSacredSiteOfSpirit(null, s)).ToList();
            if (spirits.Count == 0) return null;
            return land.GameController.NumberOfSpirits == 1 ? Strings.Get("land.sacred_site")
                : Strings.F("land.sacred_site_of", string.Join(", ", spirits.Select(s => s.ShortTitle)));
        }

        private static string Defend(IslandLocationController land)
        {
            int value = land.GameController.GetIslandLocationDefenseValue(null, land);
            return value > 0 ? Strings.F("land.defend", value) : null;
        }

        private static string Coastal(IslandLocationController land)
            => land.IsOcean ? null : land.IsCoastal(null) ? Strings.Get("land.coastal") : Strings.Get("land.inland");

        public static IEnumerable<string> Effects(IslandLocationController land)
            => land.GameController.StatusEffectControllers
                .Where(s => !s.SuppressDisplayText && !string.IsNullOrEmpty(s.DisplayText) && (s.IslandLocations?.Contains(land) ?? false))
                .Select(s => s.DisplayText);

        /// <summary>What an invader action is to do in a land, as the game's own land inspector works it
        /// out: "ravage, 3 damage, 1 dahan destroyed, 1 blight added". Null when none comes then.</summary>
        public static string Forecast(IslandLocationController location, InvaderActionType action, NextOccurrence when, bool damageOnly = false)
        {
            // No turn is under way on a board of the New Game screen.
            if (!(location is LandController land) || land.GameController.StateController == null) return null;
            if (land.GameController.WillInvaderActionOccurThisTurnOrNext(action, land, out var cards) != when) return null;
            var preview = new LandPreview(land, action, when == NextOccurrence.NextTurn, null, cards);
            var parts = new List<string>();
            string name = "forecast." + action.ToString().ToLowerInvariant() + (when == NextOccurrence.NextTurn ? ".later" : "");
            if (action == InvaderActionType.Ravage)
            {
                if (preview.InvaderCount == 0 && !land.PieceControllersInPlay.Any(Pieces.IsInvader)) return null;
                parts.Add(Strings.F("forecast.damage", Math.Max(0, preview.DamageToLand)));
            }
            var lost = new List<string>();
            var gained = new List<string>();
            foreach (IslandPieceType type in new[] { IslandPieceType.City, IslandPieceType.Town, IslandPieceType.Explorer, IslandPieceType.Dahan })
                Change(preview.GetPieceCount(type) - land.PieceControllersInPlay.Count(p => p is IslandPieceController i && i.IslandPieceType == type),
                    type.ToString().ToLowerInvariant(), lost, gained);
            Change(preview.BlightAdded, "blight", lost, gained);
            if (damageOnly) return Strings.F(name, string.Join(", ", parts));
            if (action == InvaderActionType.Build && gained.Count == 0) return null;
            if (lost.Count > 0) parts.Add(Strings.F("forecast.destroyed", string.Join(", ", lost)));
            if (gained.Count > 0) parts.Add(Strings.F("forecast.added", string.Join(", ", gained)));
            if (preview.HasCascade) parts.Add(Strings.Get("forecast.cascade"));
            return Strings.F(name, string.Join(", ", parts));
        }

        private static void Change(int by, string noun, List<string> lost, List<string> gained)
        {
            if (by < 0) lost.Add(Pieces.Counted(-by, noun));
            else if (by > 0) gained.Add(Pieces.Counted(by, noun));
        }

        // ---- the lie of the land ----

        /// <summary>The lands next to one as the board has them, the oceans on its coast among them. Asked pair by
        /// pair: the game keeps its lists of neighbours whoever they were made for, a spirit's own links in some
        /// and not in others, and would keep ours for its rules.</summary>
        public static List<IslandLocationController> Neighbours(IslandLocationController land)
            => All(land.GameController).Where(l => Touch(land, l)).ToList();

        private static bool Touch(IslandLocationController a, IslandLocationController b)
            => !a.Equals(b) && !(a.IsOcean && b.IsOcean) && a.GameController.AreLandsAdjacent(null, a, b);

        /// <summary>The lands a spirit's rule has made next to one though they do not touch (Open the Ways).</summary>
        private static string Linked(IslandLocationController location)
        {
            if (!(location is LandController land)) return null;
            var linked = new List<string>();
            var island = land.GameController.IslandController.Island;
            foreach (var spirit in land.GameController.SpiritControllers.Where(s => s.GetPropertyString("TemporaryAdjacencyKey") != null))
            {
                var links = spirit.GetTemporaryAdjacencyMatrixFromProperty();
                foreach (var other in All(land.GameController).OfType<LandController>())
                    if (!other.Equals(land) && land.GetAllLandsForController().Any(a => other.GetAllLandsForController().Any(b => links[island.GetLandMatrixIndex(a.Land), island.GetLandMatrixIndex(b.Land)] == true))
                        && !land.GameController.AreLandsAdjacent(null, land, other)) linked.Add(Name(other));
            }
            return linked.Count == 0 ? null : Strings.F("land.linked", string.Join(", ", linked.Distinct()));
        }

        /// <summary>Which of the eight ways a land lies from another as drawn, or null when either is not
        /// drawn.</summary>
        public static int? Way(IslandLocationController from, IslandLocationController to)
        {
            var a = Spot(from);
            var b = Spot(to);
            if (a == null || b == null) return null;
            return Compass.Point(b.Value.x - a.Value.x, b.Value.y - a.Value.y);
        }

        // Where a land is drawn, rightwards and up.
        private static Vector2? Spot(IslandLocationController land)
        {
            if (land.GameController != Live.Gc) return Setup.Boards.Spot(land);
            var view = Live.Island.FindLandViewOnIsland(land);
            if (view == null) return null;
            var at = view.transform.TransformPoint(view.GetCenterLocalPosition());
            var camera = Live.Island.Camera.transform;
            return new Vector2(Vector3.Dot(at, camera.right), Vector3.Dot(at, camera.up));
        }

        public static string WayName(int way) => Strings.Get("way." + Compass.Name(way));

        /// <summary>Every neighbour and which way it lies, clockwise from north.</summary>
        public static string Around(IslandLocationController land)
            => string.Join(", ", Neighbours(land).Select(l => new { Land = l, Way = Way(land, l) }).OrderBy(x => x.Way ?? 9)
                .Select(x => x.Way.HasValue ? WayName(x.Way.Value) + " " + Name(x.Land) : Name(x.Land)));

        /// <summary>How many steps each land is from one, by a single search outwards.</summary>
        public static System.Func<IslandLocationController, double> Distances(IslandLocationController from)
        {
            var steps = new Dictionary<IslandLocationController, int> { [from] = 0 };
            var left = All(from.GameController).Where(l => !l.Equals(from)).ToList();
            var edge = new List<IslandLocationController> { from };
            for (int n = 1; edge.Count > 0 && left.Count > 0; n++)
            {
                var next = left.Where(l => edge.Any(e => Touch(e, l))).ToList();
                foreach (var land in next) steps[land] = n;
                left.RemoveAll(steps.ContainsKey);
                edge = next;
            }
            return to => steps.TryGetValue(to, out int far) ? far : 99;
        }
    }
}
