using JaggedEar.Core.Text;
using Xunit;

namespace JaggedEar.Tests
{
    public class TutorialTextTests
    {
        [Theory]
        [InlineData("Let's target the Inland Jungle with the lone Explorer. Click and drag from <b>Flash Floods</b> to the Inland Jungle to use it on that land.",
            "Let's target the Inland Jungle with the lone Explorer. Choose Flash Floods, then the Inland Jungle.")]
        [InlineData("Drag the first Presence from the Energy track to the highlighted Mountain.", "Choose the first Presence of the Energy track, then the highlighted Mountain.")]
        [InlineData("We're ready to move on, so click <b>Finish Playing Cards</b> below to continue.", "We're ready to move on, so choose Finish Playing Cards to continue.")]
        [InlineData("Click the Town {Town} twice to deal it <nobr>2 Damage</nobr> and <nobr>destroy it!</nobr>", "Go to the Town and press Right twice, then Finish, to deal it 2 Damage and destroy it!")]
        [InlineData("Go ahead and use <b>Massive Flooding</b> on the top right Wetland. Remember, you can move the map with click and drag or the WASD/arrow keys.",
            "Go ahead and use Massive Flooding on the top right Wetland.")]
        [InlineData("One last tip: if you change your mind about a decision, you can use the Undo button at the bottom left.",
            "One last tip: if you change your mind about a decision, you can undo with [game.undo].")]
        [InlineData("There are two green Jungles; one is Coastal and the other is Inland. ", "There are two green Jungles; one is Coastal and the other is Inland.")]
        [InlineData("Click the highlighted Town to select it, then click the Coastal Sands to push it there.", "Choose the highlighted Town, then the Coastal Sands to push it there.")]
        public void TheMouseBecomesChoices(string text, string words) => Assert.Equal(words, TutorialText.Words(text, k => "[" + k + "]"));
    }
}
