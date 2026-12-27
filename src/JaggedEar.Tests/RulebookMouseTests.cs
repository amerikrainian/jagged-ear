using JaggedEar.Core.Text;
using Xunit;

namespace JaggedEar.Tests
{
    public class RulebookMouseTests
    {
        [Theory]
        [InlineData("In the rare case you wish to do so, right click on the Power and click a threshold to temporarily disable it (for one power usage only).",
            "In the rare case you wish to do so, press [ui.secondary] on the Power and choose a threshold to temporarily disable it (for one power usage only).")]
        [InlineData("Right click on a board to view it in full", "Go to a board to hear it in full: [buffer.line.next] and [buffer.line.prev] go through it line by line")]
        [InlineData("Drag a board from the left side to the island to add it (along with a random Spirit)", "Choose Add a board to add one (along with a random Spirit)")]
        [InlineData("Click the New Game button on the main menu to set up a game to your liking.", "Choose the New Game button on the main menu to set up a game to your liking.")]
        [InlineData("divided among them however you choose (by clicking on the Invaders you want to damage)", "divided among them however you choose (by choosing the Invaders you want to damage)")]
        [InlineData("Active Terror Level card (click to view)", "Active Terror Level card ([jump.invaders] goes to the invaders and decks, to hear it)")]
        [InlineData("Minor and Major Power card decks (click to view discard pile)", "Minor and Major Power card decks ([jump.invaders] goes to the invaders and decks, to hear their discard piles)")]
        [InlineData("To zoom in and out: use the mouse scroll wheel or +/- keys.", "")]
        [InlineData("A power must be fully resolved before another can be used.", "A power must be fully resolved before another can be used.")]
        public void TheMouseBecomesKeysAndChoices(string line, string words) => Assert.Equal(words, RulebookMouse.Words(line, k => "[" + k + "]"));
    }
}
