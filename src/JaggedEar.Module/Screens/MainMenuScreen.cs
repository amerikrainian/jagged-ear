using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Interop;
using JaggedEar.Module.UI;
using UnityEngine;
using UnityEngine.UI;
using Screen = JaggedEar.Core.Screens.Screen;

namespace JaggedEar.Module.Screens
{
    /// <summary>
    /// The main menu, which the game draws as islands whose lands are the buttons, each named by a flag:
    /// the buttons by the titles their flags carry, whether or not the flags are planted yet; then the
    /// news; then the expansions on sale. Quit asks first, as the game's Escape does (its own Quit button
    /// closes the game at once).
    /// </summary>
    public sealed class MainMenuScreen : Screen
    {
        private static MainMenuViewController View => Views.Get<MainMenuViewController>();

        public override string Key => "main_menu";
        public override string ScreenName => Strings.ScreenMainMenu;
        // The game holds its buttons under a blocker until the opening animation is done.
        public override bool IsActive() => View != null && !View.BlockingPanel.activeInHierarchy;

        public override void Build(GraphBuilder b)
        {
            var view = View;
            if (view == null) return;
            b.BeginStop("menu");
            foreach (var item in Buttons(view))
            {
                var land = item;
                b.AddItem(ControlId.Structural("menu:" + land.Title), GameNodes.Button(land.GetComponent<Button>(), () => land.Title));
            }
            b.AddItem(ControlId.Structural("menu:quit"), GameNodes.Button(() => Strings.MenuQuit, FocusMode.PressBack));
            News(b, view.NewsPanel);
            Expansions(b, view.ExpansionCarousel);
        }

        // Continue leads, being the likeliest wanted, then the islands' own order.
        private static IEnumerable<MainMenuButton> Buttons(MainMenuViewController view)
            => view.BoardParent.GetComponentsInChildren<MainMenuButton>()
                .Where(b => b.GetComponent<Button>() != null)
                .OrderBy(b => b == view.ContinueButton ? 0 : 1)
                .ThenBy(b => Order(b.Title));

        private static readonly string[] Titles =
        {
            "New Game", "Quick Play", "How to Play", "Card Library", "Statistics", "Achievements", "Options",
            "Help & Feedback", "Credits", "Multiplayer",
        };

        private static int Order(string title)
        {
            int i = Array.IndexOf(Titles, title);
            return i < 0 ? Titles.Length : i;
        }

        private static void News(GraphBuilder b, NewsPanel news)
        {
            if (!GameNodes.IsShown(news) || !news.Loaded) return;
            b.BeginStop("news").PushContext(Strings.MenuNews);
            if (!string.IsNullOrWhiteSpace(news.HeadingLabel.Content()))
                b.AddItem(ControlId.Structural("news:heading"), GameNodes.Text(() => news.HeadingLabel.Content()));
            b.AddItem(ControlId.Structural("news:text"), GameNodes.Text(() => news.DescriptionLabel.Content()));
            if (GameNodes.IsShown(news.Button))
                b.AddItem(ControlId.Structural("news:action"), GameNodes.Button(news.Button, () => news.ButtonLabel.Content()));
            if (NewsHelper.DisplayNewsItem != null)
            {
                b.AddItem(ControlId.Structural("news:next"), GameNodes.Button(() => Strings.MenuNewsNext, () => news.ShowOtherNews(1)));
                b.AddItem(ControlId.Structural("news:prev"), GameNodes.Button(() => Strings.MenuNewsPrev, () => news.ShowOtherNews(-1)));
                b.AddItem(ControlId.Structural("news:hide"), GameNodes.Button(news.HideButton, () => Strings.MenuNewsHide));
            }
            b.PopContext();
        }

        // The game shows these one at a time in turn; its own discount label is the only text on them.
        private static void Expansions(GraphBuilder b, ExpansionCarousel carousel)
        {
            if (!GameNodes.IsShown(carousel)) return;
            var shown = carousel.ExpansionButtons.Where(e => e.gameObject.activeSelf).ToList();
            if (shown.Count == 0) return;
            b.BeginStop("expansions").PushContext(Strings.MenuExpansions);
            foreach (var item in shown)
            {
                var expansion = item;
                var vt = GameNodes.Button(expansion.GetComponent<Button>(), () => ExpansionName(expansion.ProductID));
                var parts = new List<NodeAnnouncement>(vt.Announcements)
                {
                    new NodeAnnouncement(() => GameNodes.IsShown(expansion.DiscountIndicator)
                        ? expansion.DiscountIndicator.GetComponentInChildren<TMPro.TMP_Text>()?.Content() : null, kind: AnnouncementKinds.Value),
                };
                vt.Announcements = parts;
                b.AddItem(ControlId.Structural("expansion:" + expansion.ProductID), vt);
            }
            b.PopContext();
        }

        private static string ExpansionName(string product)
        {
            var known = DLCManager.AllProducts.FirstOrDefault(p => p.definition.id == product);
            string title = known?.metadata?.localizedTitle;
            return string.IsNullOrWhiteSpace(title) ? Core.Speech.SpriteName(product) : title;
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.MenuQuit, _ => FocusMode.PressBack());
        }
    }

    /// <summary>Whatever the main menu opens over itself: the first game's questions, Quick Play's
    /// choices, the warning before a game in progress is abandoned, Quit's question, a purchase.</summary>
    public sealed class MainMenuPopupScreen : PopupScreen
    {
        public override string Key => "main_menu.popup";

        protected override GameObject Popup()
        {
            var view = Views.Get<MainMenuViewController>();
            if (view == null) return null;
            var popups = new[]
            {
                view.QuitConfirmPopup, view.AbandonContinuePanel.gameObject, view.IntroPanel, view.QuickPlayMenu.gameObject,
                view.PurchasePanel.gameObject, view.BigPurchasePanel.gameObject, view.BetaPanel,
            };
            return popups.FirstOrDefault(p => p != null && p.activeInHierarchy);
        }
    }
}
