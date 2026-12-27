using System.Collections.Generic;

namespace JaggedEar.Core.Text
{
    /// <summary>What a power targets, which the game draws as icons: its target type in words.</summary>
    public static class Targets
    {
        private static readonly Dictionary<string, string> Named = new Dictionary<string, string>
        {
            { "AnotherSpirit", "another spirit" },
            { "You", "yourself" },
            { "None", "no target" },
            { "Coastal", "coastal land" },
            { "Inland", "inland land" },
            { "CoastalOrWetland", "coastal land or wetland" },
            { "CoastalLandWithCity", "coastal land with city" },
            { "JungleOrNoBlight", "jungle or land with no blight" },
            { "LandWithTownCity", "land with town or city" },
            { "LandWithoutTownCity", "land without town or city" },
            { "LandWithBeast", "land with beasts" },
            { "LandWithTwoBeast", "land with 2 beasts" },
            { "LandWithTwoDahan", "land with 2 dahan" },
            { "LandWithBlightAndInvaders", "land with blight and invaders" },
            { "LandWithRootsIncarnaAndInvaders", "land with incarna and invaders" },
            { "LandWhereDahanOutnumberTownCity", "land where dahan outnumber towns and cities" },
            { "LandWithBehemothIncarna", "land with incarna" },
            { "LandWithDeliriumIncarna", "land with incarna" },
            { "LandWithRootsIncarna", "land with incarna" },
            { "LandWithLocusIncarna", "land with incarna" },
            { "NonWetland", "any land but wetland" },
        };

        private static readonly HashSet<string> Terrain = new HashSet<string> { "Jungle", "Mountain", "Ocean", "Sands", "Wetland" };

        public static string Words(string targetType)
        {
            if (Named.TryGetValue(targetType, out var words)) return words;
            string split = Speech.SpriteName(targetType).ToLowerInvariant();
            // Two terrains run together: "JungleWetland" is either.
            var parts = Speech.SpriteName(targetType).Split(' ');
            if (parts.Length == 2 && Terrain.Contains(parts[0]) && Terrain.Contains(parts[1])) return split.Replace(" ", " or ");
            return split;
        }
    }
}
