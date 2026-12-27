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

        // A board is one picture here; the game's own drawing knows its lands, which never move on their
        // board. The ways must be those of the game to come: its 3D island is seen from behind the model, at a
        // slant of 45 degrees, its 2D one flat. The scales are the distance between joined boards here to theirs.
        private const float Scale2D = 0.18f, Scale3D = 17.36f, Slant = 0.7071f;
        // Thematic boards lie further apart in a game (IslandView.ThematicMapFactor), and not here: as measured.
        private const float Thematic2D = 1.257f, Thematic3D = 1.242f;
        private static readonly Dictionary<string, Vector2[]> _centers = new Dictionary<string, Vector2[]>();

        /// <summary>Where a land of the New Game screen's is to be seen, its board joined and turned as it is
        /// there, or null when the game has no drawing of it.</summary>
        public static Vector2? Spot(IslandLocationController location)
        {
            var view = Views.Get<NewGameViewController>();
            if (view == null || !(location is LandController land) || land.NativeOwnerBoard == null) return null;
            bool flat = GameConstants.GetBoardStyle() == BoardStyle.Classic2D;
            var centers = Centers(land.NativeOwnerBoard.Identifier, flat);
            if (land.NativeLandNumber >= centers.Length) return null;
            Vector2 at = centers[land.NativeLandNumber] / (land.NativeOwnerBoard.IsThematic ? flat ? Thematic2D : Thematic3D : 1f);
            // Only a board on the island has a place among others.
            var board = view.IslandView._boardViews.Values.FirstOrDefault(v => v != null && v.IslandBoard == land.NativeOwnerBoard);
            if (board != null) at = board.transform.localPosition + board.transform.localRotation * at;
            return flat ? at : new Vector2(at.x, at.y * Slant);
        }

        private static Vector2[] Centers(string board, bool flat)
        {
            string address = (flat ? "Board2D/" : "Board3D/") + board;
            if (_centers.TryGetValue(address, out var known)) return known;
            var load = Addressables.LoadAssetAsync<GameObject>(address);
            var drawn = load.WaitForCompletion();
            var view = drawn == null ? null : drawn.GetComponent<IslandBoardView>();
            if (view == null) Core.CoreLog.Error("boards: no drawing at " + address + ": no ways between its lands");
            var centers = view == null ? new Vector2[0] : view.LandViews.Select(l =>
            {
                // Not yet awake, a 3D land has no centre of its own to tell.
                var center = flat ? l.GetCenterLocalPosition() : l.GetComponentInChildren<MeshFilter>(true).sharedMesh.bounds.center;
                var at = view.transform.InverseTransformPoint(l.transform.TransformPoint(center));
                return flat ? new Vector2(at.x, at.y) * Scale2D : new Vector2(-at.x, at.y) * Scale3D;
            }).ToArray();
            Addressables.Release(load);
            return _centers[address] = centers;
        }
    }
}
