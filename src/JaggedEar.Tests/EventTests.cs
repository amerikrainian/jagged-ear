using System.Collections.Generic;
using System.Linq;
using JaggedEar.Core;
using JaggedEar.Core.Events;
using Xunit;

namespace JaggedEar.Tests
{
    public class EventTests
    {
        private static List<string> Capture(System.Action act)
        {
            var said = new List<string>();
            var before = Speech.Speak;
            Speech.Speak = (text, interrupt) => said.Add((interrupt ? "!" : "") + text);
            GameEvents.Events.Clear();
            try { act(); }
            finally
            {
                Speech.Speak = before;
                GameEvents.Suppressed = () => false;
                GameEvents.Discard();
            }
            return said;
        }

        [Fact]
        public void EventsAreSpokenQueuedInOrderAndLoggedNewestFirst()
        {
            var said = Capture(() =>
            {
                GameEvents.Raise(EventKinds.Phase, "Growth");
                GameEvents.Raise(EventKinds.Blight, "Blight added to A5");
                GameEvents.Flush();
            });
            Assert.Equal(new[] { "Growth", "Blight added to A5" }, said);
            Assert.Equal(new[] { "Blight added to A5", "Growth" }, GameEvents.Events.Lines);
        }

        [Fact]
        public void AReplayIsLoggedButNotSpoken()
        {
            var said = Capture(() =>
            {
                GameEvents.Suppressed = () => true;
                GameEvents.Raise(EventKinds.Fear, "2 fear");
                GameEvents.Flush();
            });
            Assert.Empty(said);
            Assert.Equal(new[] { "2 fear" }, GameEvents.Events.Lines);
        }

        [Fact]
        public void EveryKindAndGroupHasAName()
        {
            Assert.All(EventKinds.All, k => Assert.True(Core.Strings.Strings.Has("event_kind." + k.Key), k.Key));
            Assert.All(EventKinds.All.Select(k => k.Group).Distinct(), g => Assert.True(Core.Strings.Strings.Has("event_group." + g.ToString().ToLowerInvariant())));
        }
    }
}
