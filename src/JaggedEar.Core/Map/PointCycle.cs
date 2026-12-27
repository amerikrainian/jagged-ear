using System;
using System.Collections.Generic;
using System.Linq;

namespace JaggedEar.Core.Map
{
    /// <summary>
    /// Points of interest by category (Wildermouth's scanner): one pair of keys turns to the next category
    /// with something in it, another steps through its points, nearest first from where the player set
    /// out. Stepping moves the player, so the order is held from that place until they go somewhere of
    /// their own accord; or, looked through from where the player stands, it moves nobody. Points are
    /// compared by equality and read fresh on every key.
    /// </summary>
    public sealed class PointCycle<T> where T : class
    {
        private readonly Func<IReadOnlyList<string>> _categories;
        private readonly Func<string, IEnumerable<T>> _points;
        private readonly Func<T, Func<T, double>> _distances;
        private T _from, _last, _seen, _seenFrom;

        /// <summary><paramref name="distances"/> gives, for a place to set out from, how far any other is: asked
        /// once a key, so that one search may serve them all.</summary>
        public PointCycle(Func<IReadOnlyList<string>> categories, Func<string, IEnumerable<T>> points, Func<T, Func<T, double>> distances)
        {
            _categories = categories;
            _points = points;
            _distances = distances;
        }

        /// <summary>The category in hand, or null before the first.</summary>
        public string Category { get; private set; }

        public int Count => Category == null ? 0 : Points(Category).Count;

        /// <summary>To the next or previous category with something in it, round past the ends.</summary>
        public bool Turn(int step)
        {
            var all = _categories();
            int at = -1;
            for (int i = 0; i < all.Count; i++) if (all[i] == Category) at = i;
            if (at < 0) at = step > 0 ? -1 : all.Count;
            for (int i = 1; i <= all.Count; i++)
            {
                string next = all[Mod(at + step * i, all.Count)];
                if (Points(next).Count == 0) continue;
                Category = next;
                _seen = null;
                return true;
            }
            return false;
        }

        /// <summary>The next or previous point, going there; the first category that has any when this has
        /// none. Null when there is nothing anywhere.</summary>
        public T Step(int step, T here)
        {
            if (!Any()) return null;
            if (_from == null || !Equals(here, _last)) { _from = here; }
            var points = Sorted(_from);
            int at = points.IndexOf(here);
            _last = points[at >= 0 ? Mod(at + step, points.Count) : step > 0 ? 0 : points.Count - 1];
            return _last;
        }

        /// <summary>The next or previous point after the last one looked at, without going there.</summary>
        public T Look(int step, T here)
        {
            if (!Any()) return null;
            var points = Sorted(here);
            int at = Equals(here, _seenFrom) && _seen != null ? points.IndexOf(_seen) : -1;
            _seen = points[at >= 0 ? Mod(at + step, points.Count) : step > 0 ? 0 : points.Count - 1];
            _seenFrom = here;
            return _seen;
        }

        /// <summary>The point last looked at, while it is still one; or null.</summary>
        public T Seen => _seen != null && Category != null && Points(Category).Contains(_seen) ? _seen : null;

        private bool Any()
        {
            if (Count > 0) return true;
            Category = null;
            return Turn(1);
        }

        private List<T> Points(string category) => _points(category).Distinct().ToList();

        private List<T> Sorted(T origin) => origin == null ? Points(Category) : Points(Category).OrderBy(_distances(origin)).ToList();

        private static int Mod(int a, int n) => ((a % n) + n) % n;
    }
}
