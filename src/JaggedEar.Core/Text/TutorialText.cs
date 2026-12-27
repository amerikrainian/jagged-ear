using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace JaggedEar.Core.Text
{
    /// <summary>
    /// The tutorial's words with its mouse and screen put as keys and choices: "Click and drag to use
    /// &lt;b&gt;Wash Away&lt;/b&gt; on the Inland Mountain" is "Use Wash Away on the Inland Mountain". Whole
    /// sentences that only teach the mouse are replaced; the rest is reworded by rule, so a sentence a
    /// later version adds is still turned as far as the rules go. What it teaches of the game is untouched.
    /// "{key:game.undo}" stands for the player's own key.
    /// </summary>
    public static class TutorialText
    {
        private static readonly KeyValuePair<Regex, string>[] Rules = Compile(
            // Tags carry nothing here and would come between the words of a rule.
            "</?(?:b|i|nobr)>", "", "<sprite[^>]*name=\"?([^\">\\s]+)\"?[^>]*>", "{$1}", "<(?:space|voffset|size|color)[^>]*>|</(?:voffset|size|color)>", "",
            // A word with its own icon after it: "a Town {Town}".
            "\\b(\\w+) \\{\\1\\}", "$1", "\\b(\\w+) (\\w+) \\{\\1\\2\\}", "$1 $2",
            // The mouse's own lessons.
            "You can adjust your view of the Island\\..*$", "Go over the Island with the arrows or, for all eight ways, {key:map.nw} {key:map.n} {key:map.ne} {key:map.w} {key:map.e} {key:map.sw} {key:map.s} {key:map.se}. {key:map.around} names the neighbouring lands, {key:jump.map} comes to the Island from anywhere, and {key:jump.decision} goes to what is asked of you.",
            "Your Spirit summary is always accessible.*$", "{key:jump.spirit} goes to your Spirit's panel and {key:jump.cards} to your Power Cards.",
            "You can also generally right click on cards.*$", "Whatever you are on, {key:buffer.line.next} and {key:buffer.line.prev} go through it line by line.",
            "click on my picture at the bottom left of the screen", "look in the log: {key:buffer.next} turns to it",
            "View that by clicking the summary panel at the top\\.", "{key:jump.spirit} goes there.",
            " Remember, you can move the map.*$", "",
            // The panels a step waits for.
            "Click your discard pile on your summary panel at the top to take a look at them\\.", "Go to your discard pile, among your cards, to take a look at them: {key:jump.cards}, then {key:ui.regionNext}.",
            "Click your discard pile at the top to choose a card\\.", "Choose a card.",
            "Click anywhere outside the window to close your discard pile\\.", "Move away from the pile to go on.",
            "If you close the discard popup.*$", "",
            "Click the Fear deck button at the bottom of the screen to see", "Go to the fear line among the invaders, {key:jump.invaders} then {key:ui.regionNext}, to see",
            "Click anywhere outside the window to return\\.", "Move away from the line to go on.",
            "Click on the Adversary at the bottom right", "Go to the Adversary, among the invaders,",
            "you can use the Undo button at the bottom left", "you can undo with {key:game.undo}",
            // Dragging.
            "Click and drag from (.+?) to (.+?) to use it on that land", "Choose $1, then $2",
            "Click and drag (.+?) to your summary panel at the top to use it and", "Use $1 on yourself to",
            " by clicking and dragging it to your summary panel", "",
            "Click and drag (.+?) to use it on", "Use $1 on",
            "Click and drag to use", "Use",
            "Drag the (first|second) Presence from the (.+?) track to", "Choose the $1 Presence of the $2 track, then",
            // Damage and pushing.
            "Click the Town(.*?) twice to deal it", "Go to the Town$1 and press Right twice, then Finish, to deal it",
            "by clicking the piece and then the Sands", "by choosing each piece and then the Sands",
            "click the (.+?) to select it, then click (.+?) to push it there", "choose the $1, then $2 to push it there",
            "Click the Reposition on Island button to move a Presence from anywhere on the Island instead\\.", "Choose a Presence on the Island to move it instead.",
            // Hovering.
            "Hover over or right click (.+?) in your hand(?: in the top left)? to see it in detail", "Go to $1 in your hand to hear it in detail",
            "by hovering over or right clicking it", "among your cards",
            "Right click or hover over it to see", "Go to it to hear",
            "Hovering over your (.+?) shows", "Your $1 shows",
            "Hover over it to see", "Read it to hear",
            "The total Elements you have are shown below your hand of cards\\.", "{key:game.elements} reads the total Elements you have.",
            "is indicated with an icon on the land", "is read with the land",
            "click an Element on your Spirit summary panel", "choose an Element among your decisions",
            // Where things are drawn; a land may be "the top right Wetland".
            " (?:at|in|on) the (?:top|bottom)(?: left| right)?(?: corner)?(?: of (?:the screen|your summary panel|your full Spirit panel))?(?! (?:left |right )?[A-Z])", "",
            "(Finish [A-Z]\\w+(?: \\w+)?) below", "$1",
            "in your summary panel", "in your Spirit's panel",
            " indicated by the \\+2 Energy icon in", " shown in",
            "click the button on the card to", "choose to",
            "click the (first|second) button that says", "choose the $1",
            // Whatever clicking is left is choosing.
            "\\bClick(?:ing)? on\\b", "Choose", "\\bclick on\\b", "choose",
            "\\bClick to\\b", "Now", "\\bClick\\b", "Choose", "\\bclick\\b", "choose", "\\bclicking\\b", "choosing",
            "  +", " ");

        private static KeyValuePair<Regex, string>[] Compile(params string[] pairs)
        {
            var rules = new List<KeyValuePair<Regex, string>>();
            for (int i = 0; i < pairs.Length; i += 2)
            {
                bool sentence = char.ToUpperInvariant(pairs[i][0]) == 'C' && pairs[i].StartsWith("click the (", StringComparison.Ordinal);
                rules.Add(new KeyValuePair<Regex, string>(new Regex(pairs[i], sentence ? RegexOptions.IgnoreCase | RegexOptions.Singleline : RegexOptions.Singleline), pairs[i + 1]));
            }
            return rules.ToArray();
        }

        private static readonly Regex Key = new Regex("\\{key:([^}]+)\\}", RegexOptions.Compiled);
        private static readonly Regex Start = new Regex("(^|[.!?] )([a-z])", RegexOptions.Compiled);

        /// <summary>The text for the ear, <paramref name="keys"/> naming the key an action is on.</summary>
        public static string Words(string text, Func<string, string> keys)
        {
            if (string.IsNullOrEmpty(text)) return text;
            foreach (var rule in Rules) text = rule.Key.Replace(text, rule.Value);
            text = Key.Replace(text, m => keys(m.Groups[1].Value));
            return Start.Replace(text.Trim(), m => m.Groups[1].Value + m.Groups[2].Value.ToUpperInvariant());
        }
    }
}
