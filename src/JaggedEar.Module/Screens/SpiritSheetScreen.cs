using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Screens.Game;
using JaggedEar.Module.Table;
using JaggedEar.Module.UI;

namespace JaggedEar.Module.Screens
{
    /// <summary>A spirit read outside a game: who it is and how it plays, its panel, its cards.</summary>
    internal sealed class SpiritSheetScreen : Screen
    {
        private readonly SpiritController _spirit;

        private SpiritSheetScreen(SpiritController spirit) => _spirit = spirit;

        public static void Open(SpiritController spirit) => ScreenManager.Current?.PushChild(new SpiritSheetScreen(spirit));

        /// <summary>A spirit as it comes out of the box, of no game.</summary>
        public static SpiritController Make(string spirit, string aspect)
        {
            var aspects = new Dictionary<string, string>();
            if (aspect != null) aspects[spirit] = aspect;
            var progression = GameConstants.AvailableProgressionSpirits.Contains(spirit) ? new[] { spirit } : null;
            return new GameController(new Handelabra.SpiritIsland.Engine.Model.Game(GameConstants.AvailableBalancedBoards.Take(1), null, new[] { spirit }, null, progression, null, null, null, null, null, null, null,
                null, null, null, null, useTokens: false, useEvents: false, null, isGameMultiplayer: false, null, aspects)).SpiritControllers.First();
        }

        public override string Key => "spirit_sheet";
        public override bool IsActive() => false; // only ever a child
        public override string ScreenName => _spirit.TitleWithAspect;

        public override void Build(GraphBuilder b)
        {
            b.BeginStop("about").PushContext(Strings.Get("sheet.about"), positions: false);
            int i = 0;
            foreach (string line in About(_spirit))
            {
                string text = line;
                b.AddItem(ControlId.Structural("about:" + i++), GameNodes.Text(() => text));
            }
            foreach (string aspect in _spirit.AspectController != null ? Enumerable.Empty<string>() : DLCHelper.GetAllPlayableAspectsForSpirit(_spirit.Identifier))
            {
                string a = aspect;
                string title = _spirit.Spirit.SpiritDefinition.AspectDefinitions.FirstOrDefault(d => d.Identifier == a)?.Title ?? a;
                b.AddItem(ControlId.Structural("aspect:" + a), GameNodes.Button(() => Strings.F("sheet.aspect", title), () => PushChild(new SpiritSheetScreen(Make(_spirit.Identifier, a)))));
            }
            b.PopContext();
            SpiritSection.Sheet(b, _spirit, live: false);
            b.BeginStop(CardsSection.Stop).PushContext(Strings.Get("game.cards"), positions: false);
            CardsSection.Pile(b, "cards.hand", _spirit.Hand, live: false);
            if (_spirit.IsCurrentlyUsingPowerProgression) CardsSection.Pile(b, "cards.progression", _spirit.PowerProgressionDeck, live: false);
            b.PopContext();
        }

        /// <summary>A spirit's card back: complexity, strengths, style, setup, story.</summary>
        public static IEnumerable<string> About(SpiritController spirit)
        {
            var d = spirit.Spirit.SpiritDefinition;
            yield return Complexity(spirit);
            if (!d.SummaryQuestionMarks) yield return Strings.F("sheet.strengths", Bar(d.Offense), Bar(d.Control), Bar(d.Fear), Bar(d.Defense), Bar(d.Utility));
            if (!string.IsNullOrEmpty(d.SummaryNote)) yield return d.SummaryNote;
            if (d.PlayStyle != null) yield return Strings.F("sheet.play_style", string.Join(" ", d.PlayStyle));
            string setup = spirit.SetupBody;
            if (!string.IsNullOrEmpty(setup)) yield return Strings.F("sheet.setup", setup);
            if (d.Backstory != null) yield return string.Join(" ", d.Backstory);
        }

        // Drawn as bars, the figure being its height; the tallest any spirit has is the full bar.
        private static int Bar(int height) => (int)System.Math.Round(height * 100.0 / 1095);

        public static string Complexity(SpiritController spirit)
            => Strings.F("sheet.complexity", Core.Speech.SpriteName(spirit.Spirit.SpiritDefinition.Complexity.ToString()).ToLowerInvariant());

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => ParentScreen?.RemoveChild(this));
        }
    }
}
