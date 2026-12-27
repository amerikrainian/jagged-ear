using System;
using System.Linq;
using JaggedEar.Core;
using JaggedEar.Core.Input;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Decisions;
using JaggedEar.Module.Input;
using JaggedEar.Module.Interop;
using JaggedEar.Module.Table;
using UnityEngine;

namespace JaggedEar.Module.Screens.Game
{
    /// <summary>The keys of a game: the island's, and those that work from anywhere at the table.</summary>
    internal static class GameKeys
    {
        // The board looked over before a game, else the game.
        private static IMapScreen S => ScreenManager.Current as BoardMapScreen ?? (IMapScreen)GameScreen.Instance;

        public static void Register()
        {
            // The island: the letters round S lie as the ways do.
            Map("map.n", KeyCode.W, () => S.Map.Step(0));
            Map("map.ne", KeyCode.E, () => S.Map.Step(1));
            Map("map.e", KeyCode.D, () => S.Map.Step(2));
            Map("map.se", KeyCode.C, () => S.Map.Step(3));
            Map("map.s", KeyCode.X, () => S.Map.Step(4));
            Map("map.sw", KeyCode.Z, () => S.Map.Step(5));
            Map("map.w", KeyCode.A, () => S.Map.Step(6));
            Map("map.nw", KeyCode.Q, () => S.Map.Step(7));
            Map("map.around", KeyCode.S, () => S.Map.Around());
            Map("map.back", KeyCode.Backspace, () => S.Map.Back());
            // Not on a board before the game, which would not keep it.
            InputManager.Register("map.marker", Strings.BindLabel("map.marker", "map.marker"), InputCategory.Map, () => S.Map.Marker()).AddBinding(new KeyboardBinding(KeyCode.M)).When(() => Live.Running);
            Map("map.board.next", KeyCode.PageDown, () => S.Map.Board(1));
            Map("map.board.prev", KeyCode.PageUp, () => S.Map.Board(-1));
            Map("scan.next", KeyCode.RightBracket, () => S.Scanner.Point(1));
            Map("scan.prev", KeyCode.LeftBracket, () => S.Scanner.Point(-1));
            Add("scan.category.next", InputCategory.Map, new KeyboardBinding(KeyCode.RightBracket, ctrl: true), () => S.Scanner.Category(1));
            Add("scan.category.prev", InputCategory.Map, new KeyboardBinding(KeyCode.LeftBracket, ctrl: true), () => S.Scanner.Category(-1));
            Map("scan.go", KeyCode.Backslash, () => S.Scanner.GoToSeen());
            Add("scan.snap", InputCategory.Map, new KeyboardBinding(KeyCode.Backslash, shift: true), () => S.Scanner.ToggleSnap());
            for (int i = 0; i <= 9; i++)
            {
                int n = i;
                Map("map.land." + n, KeyCode.Alpha0 + n, () => S.Map.Number(n));
            }

            Ctrl("game.continue", KeyCode.Return, Continue);
            Ctrl("game.undo", KeyCode.Z, Undo);
            Ctrl("game.decision", KeyCode.D, () => Say(Asked()));
            Ctrl("game.turn", KeyCode.T, () => Say(Strings.F("game.turn", Live.Gc.TurnIndex + 1, Live.Gc.StateController.Title)));
            Ctrl("game.fear", KeyCode.F, () => Say(Invaders.Fear(Live.Gc) + ", " + Invaders.Terror(Live.Gc)));
            Ctrl("game.blight", KeyCode.B, () => Say(Invaders.Blight(Live.Gc)));
            Ctrl("game.invaders", KeyCode.I, () => Say(Invaders.Slots(Live.Gc)));
            Ctrl("game.elements", KeyCode.E, () => Say(Seated(Spirits.ElementLine)));
            Ctrl("game.energy", KeyCode.G, () => Say(Seated(s => Spirits.Energy(s) + ", " + Spirits.Plays(s))));
            Ctrl("game.spirit.next", KeyCode.N, () => Seat.Turn(1));
            Ctrl("game.spirit.prev", KeyCode.P, () => Seat.Turn(-1));

            Add("jump.decision", InputCategory.Game, new KeyboardBinding(KeyCode.D, alt: true), DecisionSection.Jump);
            Jump("jump.map", KeyCode.M, MapSection.Stop);
            Jump("jump.cards", KeyCode.C, CardsSection.Stop);
            Jump("jump.spirit", KeyCode.S, SpiritSection.Stop);
            Jump("jump.invaders", KeyCode.I, InvaderSection.Stop);
        }

        private static void Map(string key, KeyCode code, Action act) => Add(key, InputCategory.Map, new KeyboardBinding(code), act);
        private static void Ctrl(string key, KeyCode code, Action act) => Add(key, InputCategory.Game, new KeyboardBinding(code, ctrl: true), act);
        private static void Jump(string key, KeyCode code, string stop)
            => Add(key, InputCategory.Game, new KeyboardBinding(code, alt: true), () => Navigation.JumpToStop(stop));

        // Outside a game the category is off; between a key and its act the game can still have gone.
        private static void Add(string key, InputCategory category, KeyboardBinding binding, Action act)
            => InputManager.Register(key, Strings.BindLabel(key, key), category, () => { if (Live.Running || (category == InputCategory.Map && ScreenManager.Current is BoardMapScreen)) act(); }).AddBinding(binding);

        private static void Say(string text) => Speech.Say(text, interrupt: true);

        private static string Seated(Func<Handelabra.SpiritIsland.Engine.Controller.SpiritController, string> read)
        {
            string text = read(Seat.Spirit);
            return Live.Spirits.Count() > 1 ? Seat.Spirit.ShortTitle + ": " + text : text;
        }

        private static string Asked()
        {
            var prompts = Open.All().Where(d => d.Choices().Any()).Select(d => d.Asks).Where(p => !string.IsNullOrEmpty(p)).Distinct().ToList();
            return prompts.Count > 0 ? string.Join(". ", prompts) : Live.Gc.StateController.Title;
        }

        private static void Continue()
        {
            var on = Open.Continue();
            if (on != null) on.Continue();
            else Say(Strings.F("game.no_continue", Asked()));
        }

        private static void Undo()
        {
            if (!Live.View.UndoButton.isActiveAndEnabled || !Live.View.UndoButton.interactable) { Say(Strings.Get("game.no_undo")); return; }
            Say(Strings.Get("game.undone"));
            Live.View.Undo();
        }
    }
}
