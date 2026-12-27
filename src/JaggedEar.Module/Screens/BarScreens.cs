using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Handelabra;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.Engine.Model;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Interop;
using JaggedEar.Module.Table;
using JaggedEar.Module.UI;
using UnityEngine;
using UnityEngine.UI;
using Navigation = JaggedEar.Core.UI.Navigation;
using Screen = JaggedEar.Core.Screens.Screen;

namespace JaggedEar.Module.Screens
{
    /// <summary>A screen of the main menu's with the game's bar across it: its title names the screen, its
    /// right-hand button and Back make the last Tab stop. It may lie over a game (How to Play does).</summary>
    internal abstract class BarScreen<T> : Screen where T : ViewController
    {
        protected static T V => Views.Get<T>();

        public override int Layer => 20;
        public override bool Exclusive => true;
        public override bool IsActive() => V != null;
        public override string ScreenName => TheBar?.TitleLabel.Content();

        // Not every controller is told of the bar in its scene.
        private static NavigationBar TheBar
            => V == null ? null : V.NavigationBar != null ? V.NavigationBar : V.gameObject.scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<NavigationBar>()).FirstOrDefault(n => n != null);

        /// <param name="stop">False to follow on in the Tab stop already open.</param>
        protected static void Bar(GraphBuilder b, bool stop = true)
        {
            var bar = TheBar;
            if (bar == null) return;
            if (stop) b.BeginStop("bar");
            if (GameNodes.IsShown(bar.RightButton)) b.AddItem(ControlId.Structural("bar:right"), GameNodes.Button(bar.RightButton, () => bar.RightButtonLabel.Content()));
            b.AddItem(ControlId.Structural("bar:back"), GameNodes.Button(() => Strings.Get("bind.ui.back"), FocusMode.PressBack));
        }

        /// <summary>A text by its paragraphs, a line each.</summary>
        protected static void Paragraphs(GraphBuilder b, string id, IEnumerable<string> paragraphs)
        {
            int i = 0;
            foreach (string paragraph in paragraphs)
            {
                string text = paragraph;
                b.AddItem(ControlId.Structural(id + ":" + i++), GameNodes.Text(() => text));
            }
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => FocusMode.PressBack());
        }
    }

    /// <summary>Who made the game, a line per role.</summary>
    internal sealed class CreditsScreen : BarScreen<CreditsViewController>
    {
        public override string Key => "credits";
        public override string ScreenName => Strings.Get("screen.credits");

        public override void Build(GraphBuilder b)
        {
            var view = V;
            string content = view.ContentLabel.text ?? "";
            b.BeginStop("text");
            Paragraphs(b, "credits:" + view._contentIndex, Regex.Split(content, "(?:\\r?\\n){2,}").Where(p => !string.IsNullOrWhiteSpace(p)).Select(Role));
            Bar(b);
        }

        // "Programmers", then the names: a role and who had it.
        private static string Role(string block)
        {
            var lines = block.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            return lines.Count < 2 ? lines.FirstOrDefault() : lines[0] + ": " + string.Join(", ", lines.Skip(1));
        }
    }

    /// <summary>A table by its rows, the first the headers, read as a screen reader reads one.</summary>
    internal static class Tables
    {
        public static void Build(GraphBuilder b, string key, List<string[]> rows)
        {
            b.PushContext(null, Strings.Get("role.table"), positions: false);
            for (int row = 1; row <= rows.Count; row++)
            {
                b.StartRow(key, edges: true);
                for (int column = 1; column <= rows[row - 1].Length; column++)
                {
                    string content = rows[row - 1][column - 1];
                    b.AddItem(ControlId.Structural(key + ":" + row + ":" + column), new NodeVtable
                    {
                        Announcements = new[] { GameNodes.LabelPart(() => content) },
                        SearchText = () => content,
                        Cell = new TableCell
                        {
                            Table = key, Row = row, Column = column,
                            RowHeader = row > 1 && column > 1 ? rows[row - 1][0] : null,
                            ColumnHeader = row > 1 && column <= rows[0].Length ? rows[0][column - 1] : null,
                        },
                    });
                }
                b.EndRow();
            }
            b.PopContext();
        }
    }

    /// <summary>The game's statistics table, header row and all, read as a screen reader reads a table.</summary>
    internal static class StatisticsRows
    {
        public static void Build(GraphBuilder b, StatisticsPanel panel)
        {
            var heads = Cells(panel.HeaderGrid.transform);
            var cells = Cells(panel.Grid.transform);
            int columns = heads.Count;
            if (panel.IsLoading || columns < 2) { b.AddItem(ControlId.Structural("stats:loading"), GameNodes.Text(() => Strings.Get("stats.loading"))); return; }
            var rows = new List<string[]> { heads.ToArray() };
            for (int at = 0; at + columns <= cells.Count; at += columns) rows.Add(cells.GetRange(at, columns).ToArray());
            Tables.Build(b, "stats", rows);
        }

        // The rows of a table filled again are only destroyed at the frame's end.
        private static List<string> Cells(Transform grid)
            => grid.GetComponentsInChildren<StatisticsCell>().Select(c => c.GetComponentInChildren<TMPro.TMP_Text>().Content()).ToList();
    }

    internal sealed class StatisticsScreen : BarScreen<StatisticsViewController>
    {
        public override string Key => "statistics";

        public override void Build(GraphBuilder b)
        {
            var view = V;
            b.BeginStop("table");
            StatisticsRows.Build(b, view.StatisticsPanel);
            b.BeginStop("bar");
            b.AddItem(ControlId.Structural("stats:history"), GameNodes.Button(view.HistoryButton, () => view.HistoryButtonLabel.Content()));
            Bar(b, stop: false);
        }
    }

    /// <summary>How to Play: one Tab stop, the sections side by side over the page, under it the ways on, back
    /// through the pages and out.</summary>
    internal sealed class HowToPlayScreen : BarScreen<HelpViewController>
    {
        private object _page;

        public override string Key => "how_to_play";
        public override string ScreenName => base.ScreenName ?? Strings.Get("screen.how_to_play");

        public override void Build(GraphBuilder b)
        {
            var view = V;
            if (view._currentPage == null || view.ScrollView.content == null) return;
            string id = view._currentPage.Section.Identifier + ":" + view._currentPage.Identifier;
            b.BeginStop("page").PushContext(Strings.Get("help_page.sections"));
            // Coming up from the page, to the section it is of.
            b.StartRow(entry: () => view._buttons.Keys.ToList().IndexOf(view._currentPage.Section), edges: true);
            foreach (var pair in view._buttons)
            {
                var section = pair.Key;
                var vt = GameNodes.Button(() => section.Title, pair.Value.Clicked);
                vt.Announcements = vt.Announcements.Concat(new[] { GameNodes.SelectedPart(() => V?._currentPage?.Section == section) }).ToList();
                b.AddItem(ControlId.Structural("section:" + section.Identifier), vt);
            }
            b.EndRow().PopContext();
            b.PushContext(view.PageNumberLabel.text, positions: false); // as set: what is drawn is a frame behind
            int i = 0;
            foreach (var item in HelpPageReader.Read(view.ScrollView.content))
            {
                string key = "page:" + id + ":" + i++, text = item.Line;
                if (item.Table != null) Tables.Build(b, key, item.Table);
                else b.AddItem(ControlId.Structural(key), GameNodes.Text(() => text));
            }
            b.AddItem(ControlId.Structural("page:next"), GameNodes.Button(() => Strings.Get("help_page.next"), view.ShowNextPage));
            b.AddItem(ControlId.Structural("page:previous"), GameNodes.Button(() => Strings.Get("help_page.previous"), view.ShowPreviousPage));
            b.PopContext();
            Bar(b, stop: false);
        }

        // A page turned is read from its top.
        public override void OnUpdate()
        {
            var page = V?._currentPage;
            if (page == null || ReferenceEquals(page, _page)) return;
            bool turned = _page != null;
            _page = page;
            if (turned) Navigation.FocusNode(ControlId.Structural("page:" + page.Section.Identifier + ":" + page.Identifier + ":0"));
        }

        public override void OnPop() => _page = null;
    }

    /// <summary>The Card Library: its four sections, then what the one chosen holds. A spirit opens its
    /// whole panel; a card is read where it stands.</summary>
    internal sealed class CardLibraryScreen : BarScreen<CardBrowserViewController>
    {
        // The spirits as they come out of the box: rules, no game.
        private List<SpiritController> _spirits;

        public override string Key => "card_library";
        public override string ScreenName => Strings.Get("screen.card_library");

        public override void Build(GraphBuilder b)
        {
            var view = V;
            b.BeginStop("sections").PushContext(Strings.Get("library.sections"));
            for (int i = 0; i < view.Buttons.Length; i++)
            {
                var button = view.Buttons[i];
                if (!button.gameObject.activeInHierarchy) continue;
                string section = button.SectionID;
                var vt = GameNodes.Button(button.GetComponentInChildren<Button>(), () => button.Label.Content());
                vt.Announcements = vt.Announcements.Concat(new[] { GameNodes.SelectedPart(() => Section == section) }).ToList();
                b.AddItem(ControlId.Structural("library:" + section), vt);
            }
            b.PopContext();
            b.BeginStop("content");
            if (Section == "Spirit") SpiritList(b);
            else CardList(b, view.PowerCardsView.gameObject.activeSelf ? view.PowerCardsView : view.OtherCardsView.gameObject.activeSelf ? view.OtherCardsView : view.AdversariesScenariosView);
            Bar(b);
        }

        private static string Section => V == null || V._pages.Count == 0 ? null : V._pages[V._pageIndex].Key;

        private void SpiritList(GraphBuilder b)
        {
            var ids = V._pages.Where(p => p.Key == "Spirit" && p.Value != null).Select(p => p.Value).ToList();
            if (_spirits == null) _spirits = ids.Select(id => id.Split('_')).Select(p => SpiritSheetScreen.Make(p[0], p.Length > 1 ? p[1] : null)).ToList();
            foreach (var spirit in _spirits)
            {
                var s = spirit;
                if (V._filterByExpansion && s.Expansion != V._expansion) continue;
                b.AddItem(ControlId.Structural("library:spirit:" + s.IdentifierWithAspect), new NodeVtable
                {
                    Announcements = new[]
                    {
                        GameNodes.LabelPart(() => s.TitleWithAspect),
                        new NodeAnnouncement(() => SpiritSheetScreen.Complexity(s), kind: AnnouncementKinds.Value),
                    },
                    SearchText = () => s.TitleWithAspect,
                    Details = () => SpiritSheetScreen.About(s),
                    OnActivate = () => SpiritSheetScreen.Open(s),
                });
            }
        }

        private static void CardList(GraphBuilder b, LocationView place)
        {
            foreach (var view in place.GetComponentsInChildren<CardView>())
            {
                var card = view.Card;
                if (card == null) continue;
                var vt = card is AdversaryController adversary
                    ? Nodes.From(Readouts.Card, () => Cards.Every(adversary), card) : Nodes.Of(card);
                b.AddItem(ControlId.Structural("library:card:" + card.Identifier + ":" + card.InstanceIdentifier), vt);
            }
        }

        public override void OnPop() => _spirits = null;
    }
}
