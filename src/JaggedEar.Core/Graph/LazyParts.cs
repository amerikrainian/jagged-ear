using System;
using System.Collections;
using System.Collections.Generic;

namespace JaggedEar.Core.Graph
{
    /// <summary>A node's announcements put together when first read. A screen is built many times a second and
    /// one node of it is read: a readout of many parts for each would be garbage by the megabyte, and each
    /// collection of that stops the game.</summary>
    public sealed class LazyParts : IReadOnlyList<NodeAnnouncement>
    {
        private readonly Func<IReadOnlyList<NodeAnnouncement>> _make;
        private IReadOnlyList<NodeAnnouncement> _made;

        public LazyParts(Func<IReadOnlyList<NodeAnnouncement>> make) => _make = make;

        public bool IsMade => _made != null;
        private IReadOnlyList<NodeAnnouncement> Made => _made ?? (_made = _make());

        public NodeAnnouncement this[int index] => Made[index];
        public int Count => Made.Count;
        public IEnumerator<NodeAnnouncement> GetEnumerator() => Made.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
