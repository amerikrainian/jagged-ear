using System.Collections.Generic;
using JaggedEar.Core.Input;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Decisions;
using JaggedEar.Module.Interop;
using JaggedEar.Module.UI;

namespace JaggedEar.Module.Screens.Game
{
    /// <summary>The game: what is asked, the island, the spirit's cards and panel, the invaders. Letters
    /// step on the island and search everywhere else.</summary>
    internal sealed class GameScreen : CompositeScreen, IMapScreen
    {
        public static GameScreen Instance { get; private set; }

        public MapSection Map { get; }
        private readonly DecisionSection _decision;
        public Scanner Scanner { get; }

        public GameScreen()
        {
            Instance = this;
            _decision = Add(new DecisionSection());
            Map = Add(new MapSection());
            Scanner = new Scanner(Map);
            Add(new CardsSection());
            Add(new SpiritSection());
            Add(new InvaderSection());
            Add(new SpiritsSection());
        }

        public override void OnFocus()
        {
            _decision.Returned();
            base.OnFocus();
        }

        public override string Key => "game";
        public override bool IsActive() => Live.Running;
        public override bool AllowsTypeahead => !MapSection.Focused;
        public override object InitialFocusStop => DecisionSection.Stop;

        private static readonly InputCategory[] OnMap = { InputCategory.Map, InputCategory.Game, InputCategory.UI };
        private static readonly InputCategory[] OffMap = { InputCategory.Game, InputCategory.UI };
        public override IReadOnlyList<InputCategory> InputCategories => MapSection.Focused ? OnMap : OffMap;

        protected override IEnumerable<ElementAction> OwnActions()
        {
            if (Aim.Current == null) yield return new ElementAction(ActionIds.Back, Strings.Get("bind.game.menu"), _ => FocusMode.PressBack());
        }
    }
}
