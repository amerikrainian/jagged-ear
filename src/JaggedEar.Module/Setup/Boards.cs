using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.Engine.Model;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Strings;
using JaggedEar.Module.Interop;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace JaggedEar.Module.Setup
{
    /// <summary>One way a board can be joined to the island: which of its sides against which of another
    /// board's, with whatever other sides then meet.</summary>
    internal sealed class Join
    {
        public string Side, Against;
        public Dictionary<string, string> Pairs;
    }

    /// <summary>Island boards, their sides in words, and how they may be joined: the engine says what is
    /// legal, as it does for a board dragged up to the island.</summary>
    internal static class Boards
    {
        /// <summary>A side the game writes "A2" as "A side 2"; a thematic board's is the board alone.</summary>
        public static string Side(string side)
        {
            Split(side, out string board, out int number);
            return number >= 0 ? Strings.F("board.side", board, number) : Core.Speech.SpriteName(side);
        }

        /// <summary>A side with the lands along it: "A side 2, lands 1, 6, 8".</summary>
        public static string Side(string side, IslandBoardController board)
        {
            Split(side, out _, out int number);
            var lands = number < 0 || board == null ? new List<int>() : Along(board, number);
            return lands.Count == 0 ? Side(side) : Strings.F("board.side_lands", Side(side), string.Join(", ", lands));
        }

        private static List<int> Along(IslandBoardController board, int side)
        {
            var island = board.GameController.IslandController;
            return board.LandControllers.Where(l => l.NativeLandNumber > 0 && island.IsLandOnBoardSide(l, new[] { side })).Select(l => l.NativeLandNumber).OrderBy(n => n).ToList();
        }

        public static void Split(string side, out string board, out int number)
        {
            int at = side.Length;
            while (at > 0 && char.IsDigit(side[at - 1])) at--;
            board = side.Substring(0, at);
            number = at < side.Length ? int.Parse(side.Substring(at)) : -1;
        }

        /// <summary>What a board is joined to, from the layout: "side 2 against B side 0".</summary>
        public static IEnumerable<KeyValuePair<string, string>> JoinsOf(string board, IEnumerable<KeyValuePair<string, string>> layout)
        {
            foreach (var pair in layout ?? Enumerable.Empty<KeyValuePair<string, string>>())
            {
                Split(pair.Key, out string a, out _);
                Split(pair.Value, out string b, out _);
                if (a == board) yield return pair;
                else if (b == board) yield return new KeyValuePair<string, string>(pair.Value, pair.Key);
            }
        }

        /// <summary>Every way a board can join the island made of the others.</summary>
        public static List<Join> Joins(NewGameViewController view, string board, IslandController island, IEnumerable<string> others)
        {
            var found = new List<Join>();
            foreach (string other in others)
                for (int theirs = 0; theirs <= 3; theirs++)
                    for (int ours = 0; ours <= 3; ours++)
                    {
                        // The coasts meet only each other, across open water, in an archipelago.
                        if ((ours == 3) != (theirs == 3) || (ours == 3 && !DLCHelper.IsArchipelagoAllowed)) continue;
                        if (!island.IsNewBoardPairLegal(board, ours, other, theirs, out var also)) continue;
                        var pairs = new Dictionary<string, string> { [other + theirs] = board + ours };
                        foreach (var pair in also ?? new List<KeyValuePair<string, string>>()) pairs[pair.Key] = pair.Value;
                        if (view.IsBoardLayoutLegal(pairs)) found.Add(new Join { Side = board + ours, Against = other + theirs, Pairs = pairs });
                    }
            return found;
        }

        /// <summary>The island as it would be without one of its boards.</summary>
        public static IslandController Without(string board, NewGameDataContainer setup, IEnumerable<KeyValuePair<string, string>> layout)
        {
            var boards = setup.Boards.Where(b => b != board).ToList();
            var joins = layout?.Where(p => { Split(p.Key, out string a, out _); Split(p.Value, out string b, out _); return a != board && b != board; }).ToList();
            var game = new Handelabra.SpiritIsland.Engine.Model.Game(boards, joins != null && joins.Count > 0 ? joins : null, setup.Spirits.Take(boards.Count), null, null, null, null, null, null, null, null, null, null,
                null, null, null, useTokens: false, useEvents: false, null, isGameMultiplayer: false, null, null, isArchipelagoAllowed: true);
            return new GameController(game).IslandController;
        }

        // A board is one picture here; the game's own drawing knows its lands, which never move on their board.
        // The ways must be those of the game to come: its 3D island is seen from behind the model, at a slant
        // of 45 degrees, its 2D one flat.
        private const float Slant = 0.7071f;

        private sealed class Drawing
        {
            public Vector2[] Lands;
            public Vector2[] Offsets;
            public bool Turns;
        }

        // The measures the game lays its island out by (IslandView's).
        private sealed class Measures
        {
            public Vector2[] Positions;
            public int Turn, TurnOffset;
            public float Phone, Thematic, Canvas;
        }

        private static readonly Dictionary<string, Drawing> _drawings = new Dictionary<string, Drawing>();
        private static readonly Dictionary<string, Measures> _measures = new Dictionary<string, Measures>();
        private static readonly HashSet<string> _asked = new HashSet<string>();
        private static string _laid;
        private static Dictionary<string, Matrix4x4> _places;

        /// <summary>Have the game's drawings of these boards read in the background, before a key needs them: read
        /// on the key, they hold the game up.</summary>
        public static void Prepare(IEnumerable<string> boards)
        {
            bool flat = GameConstants.GetBoardStyle() == BoardStyle.Classic2D;
            Ahead(Island(flat), drawn => _measures[Island(flat)] = Measure(drawn));
            foreach (string board in boards) { string at = Address(board, flat); Ahead(at, drawn => _drawings[at] = Read(drawn, at, flat)); }
        }

        private static void Ahead(string address, System.Action<GameObject> read)
        {
            if (!_asked.Add(address)) return;
            Addressables.LoadAssetAsync<GameObject>(address).Completed += load =>
            {
                try { read(load.Result); }
                catch (System.Exception e) { Core.CoreLog.Error("boards: " + address + " could not be read ahead: " + e); }
                Addressables.Release(load);
            };
        }

        private static string Island(bool flat) => flat ? "IslandView2D" : "IslandView3D";
        private static string Address(string board, bool flat) => (flat ? "Board2D/" : "Board3D/") + board;

        private static Measures Measure(GameObject drawn)
        {
            var like = drawn.GetComponent<IslandView>();
            return new Measures
            {
                Positions = like.AdjacentBoardPositions, Turn = like.RotationIncrement, TurnOffset = like.RotationOffsetAmount,
                Phone = like.PhonePositionFactor, Thematic = like.ThematicMapFactor, Canvas = like.DefaultCanvasScale,
            };
        }

        // Read on the spot.
        private static T Now<T>(string address, System.Func<GameObject, T> read)
        {
            var load = Addressables.LoadAssetAsync<GameObject>(address);
            try { return read(load.WaitForCompletion()); }
            finally { Addressables.Release(load); }
        }

        /// <summary>Where a land of the New Game screen's is to be seen once the game is on, or null when the
        /// game has no drawing of it.</summary>
        public static Vector2? Spot(IslandLocationController location)
        {
            var view = Views.Get<NewGameViewController>();
            if (view == null || !(location is LandController land) || land.NativeOwnerBoard == null) return null;
            bool flat = GameConstants.GetBoardStyle() == BoardStyle.Classic2D;
            string board = land.NativeOwnerBoard.Identifier;
            var lands = Drawn(board, flat).Lands;
            if (land.NativeLandNumber >= lands.Length) return null;
            Vector2 at = lands[land.NativeLandNumber];
            // Only a board on the island has a place among others.
            var island = view.IslandView._island;
            if (island != null && land.GameController == island.GameController && Places(island, flat).TryGetValue(board, out var place)) at = place.MultiplyPoint3x4(at);
            return flat ? at : new Vector2(-at.x, at.y * Slant);
        }

        // The boards laid out by the game's own hand (IslandView.PositionAllBoardViews), with the measures of
        // its island in play, on stand-ins that never wake.
        private static Dictionary<string, Matrix4x4> Places(IslandController island, bool flat)
        {
            var layout = island.Island.BoardLayout;
            string key = flat + ":" + string.Join(",", island.IslandBoardControllers.Select(b => b.Identifier)) + ":"
                + (layout == null ? "" : string.Join(",", layout.Select(p => p.Key + "-" + p.Value)));
            if (key == _laid) return _places;
            var places = new Dictionary<string, Matrix4x4>();
            var root = new GameObject("JaggedEar island");
            try
            {
                if (!_measures.TryGetValue(Island(flat), out var like)) _measures[Island(flat)] = like = Now(Island(flat), Measure);
                root.SetActive(false);
                var stand = flat ? root.AddComponent<IslandView2D>() : (IslandView)root.AddComponent<IslandView3D>();
                stand.IslandBoardParent = root.transform;
                stand.AdjacentBoardPositions = like.Positions;
                stand.PhonePositionFactor = like.Phone;
                stand.RotationIncrement = like.Turn;
                stand.RotationOffsetAmount = like.TurnOffset;
                stand.ThematicMapFactor = like.Thematic;
                stand._island = island;
                foreach (var board in island.IslandBoardControllers)
                {
                    var drawn = Drawn(board.Identifier, flat);
                    var child = new GameObject(board.Identifier);
                    child.transform.SetParent(root.transform);
                    var part = child.AddComponent<IslandBoardView>();
                    part.AdjacentBoards = new IslandBoardView[4];
                    part.PositionOffsetBySide = drawn.Offsets;
                    part.RotateBoardWhenPositioning = drawn.Turns;
                    stand._boardViews[board] = part;
                }
                stand.PositionAllBoardViews(island);
                // The 2D island is on a canvas, whose units are that much smaller than the measures'.
                float unit = flat ? 1f / like.Canvas : 1f;
                foreach (var part in stand._boardViews.Values)
                    places[part.name] = Matrix4x4.TRS(part.transform.position * unit, part.transform.rotation, Vector3.one);
            }
            catch (System.Exception e) { Core.CoreLog.Error("boards: could not be laid out, no ways from one to another: " + e); }
            finally { Object.Destroy(root); }
            _laid = key;
            return _places = places;
        }

        private static Drawing Drawn(string board, bool flat)
        {
            string address = Address(board, flat);
            if (!_drawings.TryGetValue(address, out var drawing)) _drawings[address] = drawing = Now(address, drawn => Read(drawn, address, flat));
            return drawing;
        }

        private static Drawing Read(GameObject drawn, string address, bool flat)
        {
            var view = drawn == null ? null : drawn.GetComponent<IslandBoardView>();
            if (view == null)
            {
                Core.CoreLog.Error("boards: no drawing at " + address + ": no ways between its lands");
                return new Drawing { Lands = new Vector2[0], Offsets = new Vector2[0], Turns = true };
            }
            return new Drawing
            {
                Offsets = view.PositionOffsetBySide ?? new Vector2[0],
                Turns = view.RotateBoardWhenPositioning,
                // Not yet awake, a 3D land has no centre of its own to tell.
                Lands = view.LandViews.Select(l => (Vector2)l.transform.TransformPoint(
                    flat ? l.GetCenterLocalPosition() : l.GetComponentInChildren<MeshFilter>(true).sharedMesh.bounds.center) - (Vector2)view.transform.position).ToArray(),
            };
        }
    }
}
