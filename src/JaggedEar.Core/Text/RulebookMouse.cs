using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace JaggedEar.Core.Text
{
    using Strings = JaggedEar.Core.Strings.Strings;

    /// <summary>
    /// How to Play's mouse and screen put as the mod's keys and choices, a line at a time, as
    /// <see cref="TutorialText"/> does for the tutorial: "right click on the Power and click a threshold" is
    /// "press Backspace on the Power and choose a threshold". Only how a thing is done is reworded, never the
    /// rule beside it. "{key:game.undo}" stands for the player's own key, "{text:setup.move}" for the mod's
    /// own name of a choice. The online pages are left to the last, general rules.
    /// </summary>
    public static class RulebookMouse
    {
        private const string Review = "{key:buffer.line.next} and {key:buffer.line.prev} go through it line by line";

        private static readonly KeyValuePair<Regex, string>[] Rules = Compile(
            // New game.
            "customize the island and Spirits by dragging and dropping:", "customize the island and Spirits:",
            "^Drag a board from the left side to the island to add it", "Choose {text:setup.add_board} to add one",
            "^Drag a board from the island to the left side to remove it", "Choose a board, then {text:setup.remove}, to remove it",
            "^Drag an available spirit to the island to replace one", "Choose a board, then {text:setup.change_spirit}, to replace its Spirit",
            "^Drag a board on the island to rearrange it", "Choose a board, then {text:setup.move}, to rearrange it",
            "^Click the rotate button on a board to rotate it", "Choose a board, then {text:setup.rotate}, to rotate it",
            "^Right click on a board to view it in full", "Press {key:ui.secondary} on a board to go over its lands as over the island in a game",
            "^Click the button at (?:the )?bottom left to (?:switch|toggle) between", "Choose the map button after the boards to switch between",
            "Right click Spirits and boards for more info\\., Drag Spirits to Island boards to replace them\\., ", "",
            "information about Spirits by right clicking on them", "information about Spirits by choosing their board, then {text:setup.read_spirit}",
            "is indicated by an icon on the Spirit\\. To enable or disable Power Progression for a Spirit, right click on them and click the toggle at the top right of the screen",
                "is read with the Spirit. To enable or disable Power Progression for a Spirit, choose their board, then {text:setup.progression_use} or {text:setup.progression_stop}",
            "right click on them and click the button at the top left of the screen", "choose their board, then {text:setup.aspect}",
            "by clicking the button below it on the New Game screen, or by clicking on the small Adversary panel then on the desired level directly", "with {text:setup.level}, after it on the New Game screen",
            "right click a board on the New Game screen to view it in full", "press {key:ui.secondary} on a board on the New Game screen to go over its lands",
            // The table.
            "^To move around the board: .*$", "To move around the board: {key:map.nw} {key:map.n} {key:map.ne} {key:map.w} {key:map.e} {key:map.sw} {key:map.s} {key:map.se} go to the neighbouring land lying that way, {key:map.around} names the neighbouring lands, and {key:jump.map} comes to the board from anywhere.",
            "^To zoom in and out: .*$", "",
            "^Each Spirit has a panel with summary information\\..*$", "Each Spirit has a panel: {key:jump.spirit} goes to it, and {key:jump.cards} to the Spirit's cards. With multiple Spirits, {key:game.spirit.next} and {key:game.spirit.prev} go between them.",
            "^You can rearrange the Spirit panels .*$", "",
            "^The bottom of the screen contains a variety of game status information and other useful controls:", "The game status information and other useful controls:",
            "\\(click to view discard pile\\)", "({key:jump.invaders} goes to the invaders and decks, to hear their discard piles)",
            "\\(click to view (the Blight card|all Fear cards|all Invader cards)\\)", "({key:jump.invaders} goes to the invaders and decks, to hear $1)",
            "\\(click to view\\)", "({key:jump.invaders} goes to the invaders and decks, to hear it)",
            "^Undo button to change", "Undo, {key:game.undo}, to change",
            "use the integrated Undo buttons to reverse", "take back what you chose, from the end of what is asked of you ({key:jump.decision}), to reverse",
            "use the main Undo button to change", "use {key:game.undo} to change",
            "^The Spirit summary panels contain (.+?)\\. Click the Spirit's portrait to bring up the full spirit panel\\.", "The Spirit panels contain $1. {key:jump.spirit} goes to the panel.",
            "^In a single Spirit game, the default view .*$", "",
            "^In a multiple Spirit game, the default view .*$", "In a multiple Spirit game, {key:game.spirit.next} and {key:game.spirit.prev} go between Spirits.",
            "^Click the discard pile to view the cards in it\\.", "The cards in the discard pile are listed after those in hand and in play: {key:jump.cards}, then {key:ui.regionNext}.",
            "^Hover over a card in hand to see .*$", "Go to a card in hand to hear it in full: " + Review + ".",
            "^Innate power summaries show (.+?)\\. Hover over one to see .*$", "Innate powers have $1. Go to one to hear it in full: " + Review + ".",
            "click the Power Progression Deck to view the cards in it", "the cards in the Power Progression Deck are listed after the discard pile",
            "^During growth, buttons can appear in a Spirit summary panel\\. .*$", "",
            // The Spirit Phase.
            "^Click one section in the Growth Panel to choose it", "Choose one section of Growth",
            "make a decision, and click the individual action", "make a decision, and choose the individual action",
            "click and drag a Presence from your Presence Track to the board", "choose a Presence on your Presence Track, then its land",
            "click your discard pile, then choose one Power Card", "choose one Power Card from your discard pile",
            "click the Presence on the board, then the land", "choose the Presence, then the land",
            "click the Presence on the board to", "choose the Presence to",
            " using the undo buttons on the various controls\\.", ": choose {text:growth.undo}, the last thing among what is asked of you.",
            "^To undo choosing an entire section, .*$", "To undo choosing an entire section, choose all of it there.",
            "^To undo a single action, .*$", "To undo a single action, choose it there.",
            "use the main undo button instead", "use {key:game.undo} instead",
            "by clicking it in the play area", "by choosing to take it back, after the cards you can play",
            "(A card[’']s Energy cost is) in the circle in the top left corner of the card\\.", "$1 read after its name.",
            "click the Reposition on Island button on the presence panel\\. Then, click and drag one of your Presence on the Island to another permitted land", "choose {text:presence.reposition}. Then, choose one of your Presence on the Island and another permitted land",
            "To reclaim the card, click your discard pile, then click the card you wish to reclaim", "To reclaim the card, choose it among what is asked of you",
            "Click any Element on your Spirit summary panel to gain it", "Choose any Element among what is asked of you to gain it",
            "you can click on any part of the Spirit Panel to zoom it up for closer inspection", "{key:jump.spirit} goes to the Spirit Panel",
            // Powers.
            "it will be shown in your play area\\. Hover over the power to see", "it will be among what is asked of you. Go to the power to hear",
            "To use a power, click and drag to choose a target", "To use a power, choose it, then its target",
            "right click on the Power and click a threshold", "press {key:ui.secondary} on the Power and choose a threshold",
            "The tooltip and full view for each power indicates whether elemental thresholds have been met with a highlight color", "Each power says whether its elemental thresholds have been met",
            "are indicated by an icon on that land\\. Click on the icon to see the card responsible for the effect\\.", "are among that land's lines: {key:buffer.line.next} and {key:buffer.line.prev} on the land.",
            // Foresight, whose previews every land has.
            "^To access Spirit Foresight, .*$", "What Spirit Foresight shows is read with each land.",
            "^You can also tap the tab key .*$", "",
            "^Hover over a land to view a popup of (.+)$", "Go to a land to hear $1",
            "^Click on a land to view a detailed display of all the pieces in the land\\. From this display, you can interact with pieces", "Go to a land to hear all the pieces in the land. By choosing the land, you can interact with pieces",
            " When a reminder is active, an indicator by the Spirit Foresight button will appear\\.", " Reminders are the last lines among the invaders, {key:jump.invaders}.",
            "are indicated by icons on the land or Spirit themselves", "are read with the land or Spirit themselves",
            "^Quickly set a planning marker on a land by right clicking it, then clicking on a marker\\. Click a different marker to change it, or the same marker again to remove it\\.",
                "Quickly set a planning marker on a land with {key:map.marker}, then choose a marker. Choose a different marker to change it, or {text:marker.none} to remove it.",
            "^Alternatively, you can set a planning marker from Spirit Foresight .*$", "",
            // Whatever clicking is left is choosing.
            "\\bClick(?:ing)? on\\b", "Choose", "\\bclick on\\b", "choose", "\\bclicking(?: on)?\\b", "choosing",
            "\\bClick\\b", "Choose", "\\bclick\\b", "choose");

        private static readonly Regex Token = new Regex("\\{(key|text):([^}]+)\\}", RegexOptions.Compiled);

        /// <summary>A line of a page for the ear, empty when it only teaches the mouse; <paramref name="keys"/>
        /// names the key an action is on.</summary>
        public static string Words(string line, Func<string, string> keys)
        {
            if (string.IsNullOrEmpty(line)) return line;
            foreach (var rule in Rules) line = rule.Key.Replace(line, rule.Value);
            return Token.Replace(line, m => m.Groups[1].Value == "key" ? keys(m.Groups[2].Value) : Strings.Get(m.Groups[2].Value)).Trim();
        }

        private static KeyValuePair<Regex, string>[] Compile(params string[] pairs)
        {
            var rules = new KeyValuePair<Regex, string>[pairs.Length / 2];
            for (int i = 0; i < rules.Length; i++) rules[i] = new KeyValuePair<Regex, string>(new Regex(pairs[2 * i], RegexOptions.Compiled), pairs[2 * i + 1]);
            return rules;
        }
    }
}
