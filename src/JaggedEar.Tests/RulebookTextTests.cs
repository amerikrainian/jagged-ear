using JaggedEar.Core.Text;
using Xunit;

namespace JaggedEar.Tests
{
    public class RulebookTextTests
    {
        [Theory]
        [InlineData("Sun <size=130%><sprite name=\"Sun\"><size=100%>, Moon <sprite name=\"Moon\">", "Sun, Moon")]
        [InlineData("<sprite name=\"Blight\">  blight  <sprite name=\"Blight\">", "blight")]
        [InlineData("<sprite name=\"Explorer\">Explorers represent Invaders", "Explorers represent Invaders")]
        [InlineData("<sprite name=\"SacredSite\"> sacred sites <sprite name=\"SacredSite\">", "sacred sites")]
        [InlineData("<B>CITIES: 3 Health</B>  <sprite name=\"City\">", "CITIES: 3 Health")]
        [InlineData("Fast Powers (<sprite name=\"Fast\">) resolve", "Fast Powers resolve")]
        [InlineData("Gather 1 <sprite name=\"Town\">", "Gather 1 town")]
        [InlineData("have a <sprite name=\"Escalation\"> icon", "have an escalation icon")]
        [InlineData("INVADE<space=-1.8em><sprite name=\"Without\">RS", "no INVADERS")]
        [InlineData("A City <sprite name=\"City\">, Town, <sprite name=\"Town\">, or Explorer", "A City, Town, or Explorer")]
        [InlineData("8 lands and an ocean..", "8 lands and an ocean.")]
        [InlineData("On each board with <sprite name=\"Town\">/<sprite name=\"City\">, add 1 <sprite name=\"Town\">", "On each board with town/city, add 1 town")]
        [InlineData("<sprite name=\"Town\"><space=-1em><size=90%><sprite name=\"Without\">", "no town")]
        [InlineData("<size=100><sprite name=\"City\" color=#FFFFFF></size><size=75><space=-1.8em><sprite name=\"Without\"></size>", "no city")]
        [InlineData("(or cannot use it) , you may", "(or cannot use it), you may")]
        [InlineData("•...for slow Spirits", "...for slow Spirits")]
        [InlineData("•Ravage Card:One Invader Card", "Ravage Card: One Invader Card")]
        public void ALineIsReadWithoutWhatIsThereForTheEye(string raw, string said) => Assert.Equal(said, RulebookText.Line(raw));

        [Fact]
        public void ALineBrokenInMidSentenceIsMadeWhole()
        {
            Assert.Equal(new[] { "A type of Invader. Destroying a City causes Fear." }, RulebookText.Lines("A type of Invader. Destroying\na City causes Fear."));
            Assert.Equal(new[] { "the origin land is the land with your Presence from which you're targeting the Power." },
                RulebookText.Lines("the origin land is the land with your Presence from which you're targeting the\nPower."));
            Assert.Equal(new[] { "Gathered into the land." }, RulebookText.Lines("Gathered into the land\n."));
        }

        [Fact]
        public void ListItemsStayApart()
            => Assert.Equal(new[] { "Whenever you're told to:", "Choose a Minor or a Major Power, whichever of the two you like the better", "1. That you are winning!" },
                RulebookText.Lines("Whenever you're told to:\n\n•Choose a Minor or a Major Power, whichever of the two you like the better\n1.That you are winning!"));
    }
}
