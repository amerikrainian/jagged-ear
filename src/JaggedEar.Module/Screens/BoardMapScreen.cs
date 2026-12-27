using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core.Input;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Screens.Game;

namespace JaggedEar.Module.Screens
{
    /// <summary>A board of the New Game screen gone over as the island of a game is, with its keys and its
    /// scanner: with the boards it is joined to, or, one not on the island yet, by itself.</summary>
    internal sealed class BoardMapScreen : CompositeScreen, IMapScreen
    {
        private readonly IslandLocationController _start;
        private readonly string _name;

        public MapSection Map { get; }
        public Scanner Scanner { get; }

        private BoardMapScreen(string name, IslandBoardController board, Func<List<IslandLocationController>> lands)
        {
            _name = name;
            _start = board.LandControllers.FirstOrDefault(l => l.NativeLandNumber == 1);
            Map = Add(new MapSection(lands));
            Scanner = new Scanner(Map);
        }

        /// <summary>Open a board; <paramref name="joined"/> when it lies on the island being put together.</summary>
        public static void Open(string name, IslandBoardController board, bool joined)
            => ScreenManager.Current?.PushChild(new BoardMapScreen(name, board, () => joined ? Table.Lands.All(board.GameController)
                : board.LandControllers.OrderBy(l => l.NativeLandNumber).Cast<IslandLocationController>().ToList()));

        public override string Key => "board_map";
        public override string ScreenName => _name;
        public override bool IsActive() => false; // only ever a child
        public override bool AllowsTypeahead => false;

        private static readonly InputCategory[] Categories = { InputCategory.Map, InputCategory.UI };
        public override IReadOnlyList<InputCategory> InputCategories => Categories;

        public override void Build(Core.Graph.GraphBuilder b)
        {
            base.Build(b);
            if (_start != null) b.SetStart(MapSection.Id(_start));
        }

        protected override IEnumerable<ElementAction> OwnActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }
}
