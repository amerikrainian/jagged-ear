using System.Collections.Generic;
using System.Linq;
using JaggedEar.Contracts;
using JaggedEar.Core.Map;
using JaggedEar.Core.Settings;
using JaggedEar.Core.Text;
using Xunit;

namespace JaggedEar.Tests
{
    public class GameTextTests
    {
        [Theory]
        [InlineData("Gather 1 {Dahan}.", "Gather 1 dahan.")]
        [InlineData("1 Damage to 2 {Town}/{City}.", "1 Damage to 2 towns/cities.")]
        [InlineData("Destroy 3{Explorer}", "Destroy 3 explorers")]
        [InlineData("Spend {Sun}{Sun}{Plant}", "Spend sun sun plant")]
        [InlineData("a land with your {SacredSite}, or", "a land with your sacred site, or")]
        [InlineData("{+1Range} on powers", "+1 range on powers")]
        [InlineData("{RangeArrow2}", "range 2")]
        [InlineData("target land is {SandsWetland},", "target land is sands or wetland,")]
        [InlineData("x{BR}y", "x\ny")]
        [InlineData("2<sprite name=\"Water\" color=#FFFFFF>", "2 water")]
        [InlineData("<b>Plain</b>", "<b>Plain</b>")]
        [InlineData("Push up to 3 {Explorer}/{Town}.", "Push up to 3 explorers/towns.")]
        [InlineData("1 {Town}/{City}, 2 {Dahan}", "1 town/city, 2 dahan")]
        public void IconsReadAsWords(string text, string words) => Assert.Equal(words, Icons.Words(text));

        [Theory]
        [InlineData("Click a growth group to use it.", "Choose a growth group to use")]
        [InlineData("Click and drag a power to use it.", "Choose a power to use")]
        [InlineData("Click a card in hand to play it.", "Choose a card in hand to play")]
        [InlineData("Click and drag {Presence} to a land to add it.", "Choose {Presence} to add to a land")]
        [InlineData("Click a button to choose an effect on the Fear card.", "Choose an effect on the Fear card")]
        [InlineData("<size=75%><b><smallcaps>Event:</smallcaps></b></size> Click a land to push it.", "Event: Choose a land to push")]
        [InlineData("Click a {Town} to destroy it (2 left to destroy).", "Choose a {Town} to destroy (2 left to destroy)")]
        [InlineData("Choose how much Energy to pay.", "Choose how much Energy to pay")]
        public void PromptsLoseTheMouse(string hint, string prompt) => Assert.Equal(prompt, Prompts.Short(hint));

        [Theory]
        [InlineData(0, 1, "n")]
        [InlineData(1, 1, "ne")]
        [InlineData(5, 1, "e")]
        [InlineData(-1, -1, "sw")]
        public void BearingsRoundToEight(double dx, double dy, string name) => Assert.Equal(name, Compass.Name(Compass.Point(dx, dy)));

        [Fact]
        public void APartReadsShortWhenAsked()
        {
            var store = new Memory();
            Readout.Store = () => store;
            try
            {
                var land = new Readout("land", new[] { "name", "invaders" }).Shortens("invaders");
                var facts = new[] { new Fact("name", () => "A1"), new Fact("invaders", () => "1 city, 2 towns") { Short = () => "3 invaders" } };
                Assert.Equal("A1, 1 city, 2 towns", land.Line(facts));
                land.SetShort("invaders", true);
                Assert.Equal("A1, 3 invaders", land.Line(facts));
                land.Reset();
                Assert.Equal("A1, 1 city, 2 towns", land.Line(facts));
            }
            finally { Readout.Store = () => null; }
        }

        [Fact]
        public void TheWayBackIsOpposite()
        {
            for (int a = 0; a < 360; a++)
            {
                double x = System.Math.Sin(a * System.Math.PI / 180), y = System.Math.Cos(a * System.Math.PI / 180);
                Assert.Equal((Compass.Point(x, y) + 4) % 8, Compass.Point(-x, -y));
            }
        }

        [Fact]
        public void TheScannerSkipsEmptyCategoriesAndStepsNearestFirst()
        {
            var at = new Dictionary<string, int> { { "a", 0 }, { "b", 5 }, { "c", 2 } };
            var cycle = new PointCycle<string>(() => new[] { "none", "all" }, c => c == "all" ? at.Keys : Enumerable.Empty<string>(),
                p => q => System.Math.Abs(at[p] - at[q]));
            Assert.True(cycle.Turn(1));
            Assert.Equal("all", cycle.Category);
            Assert.Equal("c", cycle.Step(1, "a"));
            Assert.Equal("b", cycle.Step(1, "c"));
            Assert.Equal("a", cycle.Step(1, "b"));
            Assert.Equal("a", cycle.Look(1, "a"));
            Assert.Equal("c", cycle.Look(1, "a"));
        }

        private sealed class Memory : ISettingsStore
        {
            private readonly Dictionary<string, object> _all = new Dictionary<string, object>();
            private T Get<T>(string key, T value) => _all.TryGetValue(key, out var v) ? (T)v : value;
            public bool GetBool(string key, bool fallback) => Get(key, fallback);
            public void SetBool(string key, bool value) => _all[key] = value;
            public string GetString(string key, string fallback) => Get(key, fallback);
            public void SetString(string key, string value) => _all[key] = value;
            public int GetInt(string key, int fallback) => Get(key, fallback);
            public void SetInt(string key, int value) => _all[key] = value;
        }

        [Fact]
        public void APartCanBeSilencedAndMoved()
        {
            var store = new Memory();
            Readout.Store = () => store;
            try
            {
                var land = new Readout("land", new[] { "name", "invaders", "blight" }, "blight");
                var facts = new[] { new Fact("name", () => "A5"), new Fact("invaders", () => "town"), new Fact("blight", () => "1 blight") };
                Assert.Equal("A5, town", land.Line(facts));
                land.SetSpeaks("blight", true);
                Assert.True(land.Move("blight", -1));
                Assert.Equal("A5, 1 blight, town", land.Line(facts));
                Assert.False(land.Move("name", -1));
                land.Reset();
                Assert.Equal("A5, town", land.Line(facts));
            }
            finally { Readout.Store = () => null; }
        }

        [Fact]
        public void APartAddedLaterTakesItsPlace()
            => Assert.Equal(new[] { "c", "a", "b" }, Readout.Merge(new[] { "c", "a" }, new[] { "a", "b", "c" }));
    }
}
