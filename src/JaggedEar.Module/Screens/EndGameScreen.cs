using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Interop;
using JaggedEar.Module.Table;
using JaggedEar.Module.UI;
using UnityEngine;
using UnityEngine.UI;
using Screen = JaggedEar.Core.Screens.Screen;

namespace JaggedEar.Module.Screens
{
    /// <summary>A finished game: how it ended, the spirits, the island as it was left, the figures, then
    /// where to go. The game keeps the details behind a button; here they are all in the list.</summary>
    internal sealed class EndGameScreen : Screen
    {
        private static EndGameViewController V => Views.Get<EndGameViewController>();

        public override string Key => "end_game";
        public override string ScreenName => Strings.Get(V != null && V.WinPanel.gameObject.activeSelf ? "end.victory" : "end.defeat");
        public override bool IsActive() => V != null && V._gameController != null;

        public override void Build(GraphBuilder b)
        {
            var view = V;
            var gc = view._gameController;
            var panel = view.WinPanel.gameObject.activeSelf ? view.WinPanel : view.LosePanel;
            b.BeginStop("result");
            b.AddItem(ControlId.Structural("end:result"), GameNodes.Text(() => panel.ResultLabel.Content()));
            b.AddItem(ControlId.Structural("end:score"), GameNodes.Text(() => Strings.F("end.score", gc.GetGameScore(), gc.GetDifficultyRating(), gc.TurnIndex + 1)));
            foreach (var spirit in gc.SpiritControllers)
            {
                var s = spirit;
                var vt = Nodes.Of(s);
                vt.OnActivate = () => SpiritSheetScreen.Open(s);
                b.AddItem(ControlId.Structural("end:spirit:" + s.Identifier), vt);
            }
            b.AddItem(ControlId.Structural("end:fear"), GameNodes.Text(() => Invaders.Fear(gc) + ", " + Invaders.Terror(gc)));
            b.AddItem(ControlId.Structural("end:blight"), GameNodes.Text(() => Invaders.Blight(gc)));
            if (GameNodes.IsShown(view.ReducedDifficultyIndicator.transform))
                b.AddItem(ControlId.Structural("end:reduced"), GameNodes.Text(() => view.ReducedDifficultyIndicator.GetComponentInChildren<TMPro.TMP_Text>().Content()));

            b.BeginStop("island").PushContext(Strings.Get("game.map"));
            foreach (var land in Lands.All()) b.AddItem(ControlId.Structural("end:land:" + land.Identifier), Nodes.Of(land));
            b.PopContext();

            b.BeginStop("statistics").PushContext(Strings.Get("end.statistics"), positions: false);
            StatisticsRows.Build(b, view.StatisticsPanel);
            b.PopContext();

            b.BeginStop("buttons");
            foreach (var button in view.ButtonPanel.GetComponentsInChildren<Button>())
            {
                // What the details and the statistics hold is above.
                if (button.name == "Details Button" || button == view.StatisticsButton || button.name == "Text Chat Button") continue;
                b.AddItem(ControlId.Structural("end:button:" + button.name), GameNodes.Button(button));
            }
        }

        private bool _shared;

        // What came of Share, which the game shows for a moment.
        public override void OnUpdate()
        {
            bool shown = V != null && V.ShareResultPanel.alpha > 0.5f && V.ShareResultPanel.gameObject.activeInHierarchy;
            if (shown && !_shared) Core.Speech.Say(V.ShareResultLabel.Content());
            _shared = shown;
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => FocusMode.PressBack());
        }
    }

    /// <summary>Over the end of a game: a second wave, the step up offered to a beginner who won.</summary>
    internal sealed class EndGamePopupScreen : PopupScreen
    {
        public override string Key => "end_game.popup";

        protected override GameObject Popup()
        {
            var view = Views.Get<EndGameViewController>();
            if (view == null) return null;
            var wave = view.SecondWavePanel;
            return new[] { wave.PurchasePanel.gameObject, wave.BoardMismatchPanel, wave.gameObject, view.LevelUpPanel }
                .FirstOrDefault(p => p != null && p.activeInHierarchy);
        }
    }
}
