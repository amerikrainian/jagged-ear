using System.Collections.Generic;
using System.Linq;
using JaggedEar.Core.Settings;

namespace JaggedEar.Module.Table
{
    /// <summary>The readouts of the game's things, each with its parts in their default order and those
    /// silent until asked for (the buffer has them all).</summary>
    internal static class Readouts
    {
        public static readonly Readout Land = new Readout("land", new[]
        {
            "name", "target", "scenario", "invaders", "dahan", "presence", "sacred_site", "blight", "tokens", "defend", "isolated", "ravage", "build",
            "marker", "coastal", "effects", "ravage_later", "build_later", "neighbours",
        }, "coastal", "effects", "ravage_later", "build_later", "neighbours").Shortens("invaders", "ravage", "ravage_later");

        public static readonly Readout Power = new Readout("power", new[]
        {
            "name", "state", "cost", "speed", "elements", "reach", "type", "effect", "thresholds",
        }, "type").Shortens("cost", "reach", "thresholds");

        public static readonly Readout Innate = new Readout("innate", new[]
        {
            "name", "state", "speed", "met", "reach", "effect", "thresholds",
        }).Shortens("reach", "thresholds");

        public static readonly Readout Card = new Readout("card", new[] { "name", "state", "effect" });

        public static readonly Readout Spirit = new Readout("spirit", new[] { "name", "state", "energy", "plays", "elements", "lands" }, "lands").Shortens("energy", "plays");

        public static IEnumerable<Readout> All => new[] { Land, Power, Innate, Card, Spirit };

        public static Readout Find(string key) => All.FirstOrDefault(r => r.Key == key);
    }
}
