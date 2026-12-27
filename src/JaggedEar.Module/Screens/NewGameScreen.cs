using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.Engine.Model.Definitions;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Screens;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Interop;
using JaggedEar.Module.Setup;
using JaggedEar.Module.UI;
using UnityEngine;
using Screen = JaggedEar.Core.Screens.Screen;

namespace JaggedEar.Module.Screens
{
    /// <summary>
    /// Setting up a game, which the game does by dragging spirits and boards about: here a row per board
    /// with its spirit, Enter opening all that can be done with it, then the adversaries and scenario,
    /// then the options and Start. Each change goes through the method the drop would have called.
    /// </summary>
    internal sealed class NewGameScreen : Screen
    {
        private string _status;

        private static NewGameViewController V => Views.Get<NewGameViewController>();
        private static NewGameDataContainer Setup => NewGameDataContainer.Instance;

        public override string Key => "new_game";
        public override string ScreenName => Strings.Get("screen.new_game");
        public override bool IsActive() => V != null && Setup != null && V.IslandView != null;

        public override void Build(GraphBuilder b)
        {
            var view = V;
            if (view == null) return;
            bool wave = Setup.SecondWaveGameController != null;
            b.BeginStop("boards").PushContext(Strings.Get("setup.island"), positions: false);
            if (wave) b.AddItem(ControlId.Structural("setup:wave"), GameNodes.Text(() => view.SecondWaveHintLabel.Content()));
            foreach (var board in InPlay(view))
            {
                string id = board.name;
                b.AddItem(ControlId.Structural("setup:board:" + id), new NodeVtable
                {
                    Announcements = new[]
                    {
                        new NodeAnnouncement(() => BoardName(id), kind: AnnouncementKinds.Label),
                        new NodeAnnouncement(() => SpiritOn(id), kind: AnnouncementKinds.Value),
                        new NodeAnnouncement(() => Joined(id), kind: AnnouncementKinds.Value),
                    },
                    SearchText = () => SpiritOn(id),
                    Details = () => BoardDetails(id),
                    OnActivate = () => { if (wave) SheetOf(id); else Manage(id); },
                    OnSecondary = () => { if (BoardView(id) is NewGameBoardItemView at) BoardMapScreen.Open(BoardName(id), at.IslandBoard, joined: true); },
                });
            }
            if (!wave)
            {
                b.AddItem(ControlId.Structural("setup:add"), GameNodes.Button(() => Strings.Get("setup.add_board"), AddBoard, () => Setup.Boards.Count < MaxBoards));
                if (Setup.Boards.Count > 1 && !Thematic)
                    b.AddItem(ControlId.Structural("setup:layout"), GameNodes.Button(() => Strings.Get("setup.default_layout"), DefaultLayout));
                if (view.ToggleBoardSideButton.gameObject.activeSelf)
                    {
                    // The label is blank while the boards turn over: the side is said once they have.
                    var side = GameNodes.Button(view.ToggleBoardSideButton, () => null);
                    side.Announcements = new[] { new NodeAnnouncement(() => view.BoardSideLabel.text, live: true, kind: AnnouncementKinds.Label) }.Concat(side.Announcements.Skip(1)).ToList();
                    side.SearchText = () => view.BoardSideLabel.text;
                    b.AddItem(ControlId.Structural("setup:side"), side);
                }
                b.AddItem(ControlId.Structural("setup:sort"), GameNodes.Button(view.SpiritContainer.SortButton, () => Strings.F("setup.sort", view.SpiritContainer.SortButtonLabel.Content())));
            }
            if (view.BoardWarningIndicator.activeSelf) b.AddItem(ControlId.Structural("setup:warning"), GameNodes.Text(() => Strings.Get("setup.board_warning")));
            b.PopContext();

            b.BeginStop("challenge").PushContext(Strings.Get("setup.challenge"), positions: false);
            Adversary(b, "adversary", view.AdversarySelector);
            Adversary(b, "supporting", view.SupportingAdversarySelector);
            var scenarios = view.ScenarioSelector;
            b.AddItem(ControlId.Structural("setup:scenario"), Selector(Strings.Get("setup.scenario"), scenarios, id => DefinitionCache.FindDefinitionByIdentifier<ScenarioDefinition>(id).Title,
                id => DLCHelper.IsScenarioPlayable(id), id => DefinitionCache.FindDefinitionByIdentifier<ScenarioDefinition>(id).Expansion));
            b.AddItem(ControlId.Structural("setup:difficulty"), GameNodes.Text(() => view.DifficultyLabel.Content().Replace("*", ", " + Strings.Get("setup.reduced"))));
            b.PopContext();

            b.BeginStop("start");
            if (!wave) b.AddItem(ControlId.Structural("setup:options"), GameNodes.Button(view.ReducedDifficultyButton, () => view.ReducedDifficultyButtonLabel.Content()));
            b.AddItem(ControlId.Structural("setup:start"), GameNodes.Button(() => Strings.Get("setup.start"), view.StartGame));
            if (view.BackButton.gameObject.activeInHierarchy) b.AddItem(ControlId.Structural("setup:back"), GameNodes.Button(view.BackButton));
        }

        // ---- the island ----

        private static IEnumerable<NewGameBoardItemView> InPlay(NewGameViewController view)
            => Setup.Boards.Select(BoardView).Where(v => v != null);

        private static NewGameBoardItemView BoardView(string id)
            => V.IslandView._boardViews.Values.OfType<NewGameBoardItemView>().FirstOrDefault(v => v != null && v.name == id);

        private static bool Thematic => V._usingThematicMap;

        private static int MaxSpirits => DLCHelper.MaximumNumberOfSpirits;
        private static int MaxBoards => MaxSpirits + (DLCHelper.IsExtraIslandBoardAllowed ? 1 : 0);

        private static string BoardName(string id) => Strings.F("board.name", DefinitionCache.FindDefinitionByIdentifier<IslandBoardDefinition>(id).Title);

        private static string SpiritOn(string id)
        {
            var spirit = BoardView(id)?.SpiritItemView;
            if (spirit == null || spirit._spirit == null) return Strings.Get("setup.no_spirit");
            return Title(spirit) + (Setup.ProgressionSpirits.Contains(spirit.SpiritIdentifier) ? ", " + Strings.Get("setup.progression_on") : "");
        }

        private static string Title(NewGameSpiritItemView view) => view._spirit.TitleWithAspect;

        private static IEnumerable<KeyValuePair<string, string>> Layout
            => Setup.BoardLayout ?? (Setup.Boards.Count > 1 ? V.IslandView._island?.GameController.Game.BoardLayout : null);

        private static string Joined(string id)
        {
            if (Thematic) return null;
            var joins = Boards.JoinsOf(id, Layout).Select(j => Strings.F("board.join", Boards.Side(j.Key), Boards.Side(j.Value))).ToList();
            return joins.Count == 0 ? null : string.Join(", ", joins);
        }

        private static IEnumerable<string> BoardDetails(string id)
        {
            var view = BoardView(id);
            if (view == null) yield break;
            var spirit = view.SpiritItemView;
            if (spirit != null) foreach (string line in SpiritSheetScreen.About(spirit._spirit)) yield return line;
        }

        private static void SheetOf(string id)
        {
            var spirit = BoardView(id)?.SpiritItemView;
            if (spirit != null) SpiritSheetScreen.Open(spirit._spirit);
        }

        // Everything that can be done with one board.
        private void Manage(string id)
        {
            var board = BoardView(id);
            if (board == null) return;
            var spirit = board.SpiritItemView;
            var options = new List<ChoiceOption>();
            if (spirit != null) options.Add(new ChoiceOption(Strings.Get("setup.read_spirit"), () => SheetOf(id)));
            options.Add(new ChoiceOption(Strings.Get(spirit != null ? "setup.change_spirit" : "setup.choose_spirit"), () => ChooseSpirit(id)));
            if (spirit != null)
            {
                string who = spirit.SpiritIdentifier;
                if (DLCHelper.GetAllPlayableAspectsForSpirit(who).Any()) options.Add(new ChoiceOption(Strings.Get("setup.aspect"), () => ChooseAspect(id)));
                if (spirit._spirit.Spirit.SpiritDefinition.PowerProgressionIdentifiers?.Any() == true)
                {
                    bool on = Setup.ProgressionSpirits.Contains(who);
                    options.Add(new ChoiceOption(Strings.Get(on ? "setup.progression_stop" : "setup.progression_use"), () =>
                    {
                        if (on) Setup.RemoveProgression(who, updatePrefs: true);
                        else Setup.AddProgression(who, updatePrefs: true);
                        spirit.UpdateProgressionIndicator();
                    }));
                }
            }
            if (Setup.Boards.Count > 1 && !Thematic && board.CanBeDragged()) options.Add(new ChoiceOption(Strings.Get("setup.move"), () => Move(id)));
            if (board.RotateButton.gameObject.activeSelf) options.Add(new ChoiceOption(Strings.Get("setup.rotate"), () => board.RotateClicked()));
            if (board.CanBeDragged()) options.Add(new ChoiceOption(Strings.Get("setup.remove"), () => Remove(id)));
            ChoiceSubmenuScreen.Open(BoardName(id), options);
        }

        private static void ChooseSpirit(string id)
        {
            var board = BoardView(id);
            var options = new List<ChoiceOption>();
            bool room = board.SpiritItemView != null || Setup.Spirits.Count < MaxSpirits;
            if (room)
                foreach (Transform child in V.SpiritContainer.ItemParent)
                {
                    var spirit = child.GetComponent<NewGameSpiritItemView>();
                    if (spirit == null || spirit._spirit == null) continue;
                    bool mine = DLCHelper.IsSpiritPlayable(spirit.SpiritIdentifier);
                    options.Add(new ChoiceOption(Title(spirit), () => V.ReplaceSpiritOnBoard(BoardView(id), spirit),
                        SpiritSheetScreen.Complexity(spirit._spirit) + (mine ? "" : ", " + Needs(spirit.ExpansionIdentifier)), mine)
                    { Details = () => SpiritSheetScreen.About(spirit._spirit) });
                }
            // One already on the island changes places with this board's.
            foreach (string other in Setup.Boards.Where(o => o != id))
            {
                var spirit = BoardView(other)?.SpiritItemView;
                if (spirit != null) options.Add(new ChoiceOption(Title(spirit), () => V.ReplaceSpiritOnBoard(BoardView(id), spirit), Strings.F("setup.swap", BoardName(other))));
            }
            ChoiceSubmenuScreen.Open(Strings.F("setup.spirit_for", BoardName(id)), options);
        }

        private static string Needs(string expansion)
            => Strings.F("setup.needs", string.IsNullOrEmpty(expansion) ? Strings.Get("setup.expansion") : Core.Speech.SpriteName(expansion));

        private static void ChooseAspect(string id)
        {
            var spirit = BoardView(id).SpiritItemView._spirit;
            var aspects = new List<string> { null };
            aspects.AddRange(DLCHelper.GetAllPlayableAspectsForSpirit(spirit.Identifier));
            var definitions = spirit.Spirit.SpiritDefinition.AspectDefinitions;
            ChoiceSubmenuScreen.Open(Strings.Get("setup.aspect"), aspects.Select(a => new ChoiceOption(
                a == null ? Strings.Get("setup.no_aspect") : definitions.FirstOrDefault(d => d.Identifier == a)?.Title ?? a, () =>
                {
                    Setup.SetAspect(spirit.Identifier, a);
                    V.RefreshIslandView(animated: false, null);
                    V.UpdateRequiredExpansionToggles();
                })).ToList(), aspects.IndexOf(spirit.AspectController?.Identifier));
        }

        // ---- boards ----

        private static void AddBoard()
        {
            var options = new List<ChoiceOption>();
            foreach (Transform child in V.BoardContainer.ItemParent)
            {
                var board = child.GetComponent<NewGameBoardItemView>();
                if (board == null || board.IslandBoard == null) continue;
                string id = board.name;
                bool mine = DLCHelper.IsBoardPlayable(id);
                options.Add(new ChoiceOption(BoardName(id), () => Place(id), mine ? null : Strings.Get("setup.needs_expansion"), mine) { OnSecondary = () => BoardMapScreen.Open(BoardName(id), board.IslandBoard, joined: false) });
            }
            Boards.Prepare(V.BoardContainer.ItemParent.Cast<Transform>().Select(c => c.GetComponent<NewGameBoardItemView>()).Where(v => v != null && v.IslandBoard != null).Select(v => v.name));
            ChoiceSubmenuScreen.Open(Strings.Get("setup.add_board"), options);
        }

        // The first board simply lies there, and thematic ones have their places; any other is joined.
        private static void Place(string id)
        {
            bool spirit = Setup.Spirits.Count < MaxSpirits;
            if (Setup.Boards.Count == 0 || Thematic) { Lay(id, null, null, null, spirit); return; }
            var joins = Boards.Joins(V, id, V.IslandView._island, Setup.Boards);
            PickJoin(id, joins, Container(id)?.IslandBoard, join => Lay(id, join.Pairs, null, null, spirit));
        }

        private static NewGameBoardItemView Container(string id) => V.BoardContainer.GetBoardView(id);

        private static void Lay(string id, Dictionary<string, string> joins, string spirit, string aspect, bool addSpirit)
        {
            V.AddBoardToIsland(id, joins, spirit, null, refreshIsland: true, setMultiplayerProperties: true, aspect, addSpirit);
            V.ShowStatus(null);
            Navigation.FocusNode(ControlId.Structural("setup:board:" + id));
        }

        private static void PickJoin(string id, List<Join> joins, IslandBoardController board, Action<Join> take)
        {
            if (joins.Count == 0) { Core.Speech.Say(Strings.Get("setup.no_join"), interrupt: true); return; }
            ChoiceSubmenuScreen.Open(Strings.F("setup.join", BoardName(id)), joins.Select(j =>
            {
                Boards.Split(j.Against, out string other, out _);
                string also = j.Pairs.Count > 1 ? Strings.F("setup.also", string.Join(", ", j.Pairs.Where(p => p.Key != j.Against && p.Value != j.Against)
                    .Select(p => Strings.F("board.join", Boards.Side(p.Key), Boards.Side(p.Value))))) : null;
                return new ChoiceOption(Strings.F("board.join", Boards.Side(j.Side, board), Boards.Side(j.Against, BoardView(other)?.IslandBoard)), () => take(j), also);
            }).ToList());
        }

        private static void Move(string id)
        {
            var board = BoardView(id);
            var layout = Layout?.ToList();
            var island = Boards.Without(id, Setup, layout);
            PickJoin(id, Boards.Joins(V, id, island, Setup.Boards.Where(o => o != id)), board.IslandBoard, join =>
            {
                string spirit = board.SpiritItemView?.SpiritIdentifier, aspect = board.SpiritItemView?.AspectIdentifier;
                bool progression = spirit != null && Setup.ProgressionSpirits.Contains(spirit);
                Setup.BoardLayout = layout;
                Setup.RemoveBoard(id);
                if (spirit != null) Setup.RemoveSpirit(spirit);
                Lay(id, join.Pairs, spirit, aspect, addSpirit: false);
                if (progression) Setup.AddProgression(spirit, updatePrefs: false);
            });
        }

        // As dropping it back among the unused boards.
        private static void Remove(string id)
        {
            var board = BoardView(id);
            board.transform.SetParent(V.BoardContainer.ItemParent);
            board.Clear();
            V.RemoveBoardFromIsland(board);
            V.BoardContainer.Sort();
        }

        private static void DefaultLayout()
        {
            Setup.UseDefaultBoardLayout();
            V.RefreshIslandView(animated: false, null);
            Core.Speech.Say(string.Join(". ", Setup.Boards.Select(id => BoardName(id) + ", " + Joined(id))), interrupt: true);
        }

        // ---- the challenge ----

        private static void Adversary(GraphBuilder b, string key, NewGameAdversarySelector selector)
        {
            string label = Strings.Get("setup." + key);
            b.AddItem(ControlId.Structural("setup:" + key), Selector(label, selector, id => DefinitionCache.FindDefinitionByIdentifier<AdversaryDefinition>(id).Title,
                DLCHelper.IsAdversaryPlayable, id => DefinitionCache.FindDefinitionByIdentifier<AdversaryDefinition>(id).Expansion));
            if (selector.SelectedIdentifier == null) return;
            var vt = GameNodes.Button(() => Strings.Get("setup.level"), () => PickLevel(selector), () => selector.LevelButton.interactable);
            vt.ControlType = ControlTypes.Slider;
            vt.Announcements = vt.Announcements.Concat(new[] { new NodeAnnouncement(() => LevelName(Level(selector)), kind: AnnouncementKinds.Value) }).ToList();
            vt.StateText = () => LevelName(Level(selector));
            vt.OnAdjust = (sign, large) => SetLevel(selector, Mathf.Clamp((Level(selector) ?? 0) + sign, 0, 6));
            vt.Details = () => CardOf(selector) is AdversaryController a ? Table.Cards.Adversary(a, all: true).Split('\n') : null;
            b.AddItem(ControlId.Structural("setup:" + key + ":level"), vt);
        }

        private static CardController CardOf(NewGameModifierSelector selector) => selector._cardView != null ? selector._cardView.Card : null;

        private static int? Level(NewGameAdversarySelector s) => s.IsSupportingAdversary ? Setup.SupportingAdversaryLevel : Setup.AdversaryLevel;

        private static string LevelName(int? level) => level > 0 ? level.ToString() : Strings.Get("setup.base_level");

        private static void SetLevel(NewGameAdversarySelector selector, int level)
        {
            if (!selector.LevelButton.interactable) return;
            int? value = level == 0 ? (int?)null : level;
            if (selector.IsSupportingAdversary) Setup.SupportingAdversaryLevel = value;
            else Setup.AdversaryLevel = value;
            selector.UpdateLevelLabel(value);
            selector.OnLevelChanged.Invoke();
        }

        private static void PickLevel(NewGameAdversarySelector selector)
        {
            var levels = (CardOf(selector) as AdversaryController)?.AdversaryLevelControllers.ToList();
            var options = new List<ChoiceOption> { new ChoiceOption(LevelName(null), () => SetLevel(selector, 0)) };
            foreach (var level in levels ?? new List<AdversaryLevelController>())
            {
                int n = level.LevelNumber;
                options.Add(new ChoiceOption(Strings.F("adversary.level", n, level.GameEffectTitle, level.GameEffectBody), () => SetLevel(selector, n)));
            }
            ChoiceSubmenuScreen.Open(Strings.Get("setup.level"), options, Level(selector) ?? 0);
        }

        private static NodeVtable Selector(string label, NewGameModifierSelector selector, Func<string, string> title, Func<string, bool> mine, Func<string, string> expansion)
        {
            Func<string> value = () => selector.SelectedIdentifier == null ? Strings.Get("setup.none") : title(selector.SelectedIdentifier);
            return new NodeVtable
            {
                ControlType = ControlTypes.ComboBox,
                Announcements = new List<NodeAnnouncement>
                {
                    GameNodes.LabelPart(() => label),
                    new NodeAnnouncement(value, live: true, kind: AnnouncementKinds.Value),
                    GameNodes.DisabledPart(() => selector.Dropdown.interactable),
                },
                SearchText = () => label,
                Details = () => CardOf(selector) == null ? null : Table.Cards.Body(CardOf(selector))?.Split('\n'),
                OnActivate = () =>
                {
                    if (!selector.Dropdown.interactable) return;
                    var ids = selector._optionIdentifiers.ToList();
                    var options = new List<ChoiceOption> { new ChoiceOption(Strings.Get("setup.none"), () => selector.SelectIdentifier(null)) };
                    options.AddRange(ids.Select(id => new ChoiceOption(title(id), () => selector.SelectIdentifier(id), mine(id) ? null : Needs(expansion(id)), mine(id))));
                    ChoiceSubmenuScreen.Open(label, options, selector.Dropdown.value, speakTitle: false);
                },
            };
        }

        // ---- the screen ----

        // What Start says when the setup will not do, and the turn limit's notice.
        public override void OnUpdate()
        {
            var view = V;
            if (view == null) return;
            if (Time.frameCount % 30 == 0) Boards.Prepare(Setup.Boards);
            string now = view.StatusContainer.activeInHierarchy ? view.StatusLabel.Content() : null;
            if (now == _status) return;
            _status = now;
            if (!string.IsNullOrEmpty(now)) Core.Speech.Say(now);
        }

        public override void OnPop() => _status = null;

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => FocusMode.PressBack());
        }
    }

    /// <summary>Over the setup: the story that builds a first island, the play options, a purchase.</summary>
    internal sealed class NewGamePopupScreen : PopupScreen
    {
        public override string Key => "new_game.popup";

        private static NewGameViewController V => Views.Get<NewGameViewController>();

        private static GameObject Options
        {
            get
            {
                for (var t = V.UnlimitedUndoToggle.transform.parent; t != null; t = t.parent)
                    if (t.name == "Play Options Panel") return t.gameObject;
                return V.ReducedDifficultyPanel.gameObject;
            }
        }

        protected override GameObject Popup()
        {
            var view = V;
            if (view == null) return null;
            return new[] { view.PurchasePanel.gameObject, view.BigPurchasePanel.gameObject, view.StoryPanel.gameObject, Options }.FirstOrDefault(p => p != null && p.activeInHierarchy);
        }

        // An option's explanation changes with it: "Disable to avoid having blighted island effects."
        protected override NodeVtable Node(Component c)
        {
            var vt = base.Node(c);
            var option = c.GetComponent<NewGameToggle>();
            if (option != null) vt.Announcements = vt.Announcements.Concat(new[] { GameNodes.TooltipPart(() => option.DescriptionLabel.Content()) }).ToList();
            return vt;
        }

        public override void Build(GraphBuilder b)
        {
            var story = V.StoryPanel;
            if (Popup() != story.gameObject) { base.Build(b); return; }
            b.PushContext(null, Strings.RoleDialog);
            b.AddItem(ControlId.Structural("story:" + story.DescriptionLabel.text), GameNodes.Text(() => story.DescriptionLabel.text));
            int i = 0;
            foreach (var button in story.ButtonParent.GetComponentsInChildren<NewGameStoryButton>())
            {
                var choice = button;
                b.AddItem(ControlId.Structural("story:" + story.DescriptionLabel.text + i++), GameNodes.Button(choice.GetComponent<UnityEngine.UI.Button>(),
                    () => string.Join(", ", choice.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.Content().TrimEnd('.')).Reverse())));
            }
            b.PopContext();
        }
    }
}
