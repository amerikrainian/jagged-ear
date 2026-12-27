namespace JaggedEar.Core.Input
{
    /// <summary>
    /// The input layer an action belongs to. Screens declare which categories they use
    /// (<see cref="Screens.Screen.InputCategories"/>, in priority order); the live set each frame is the
    /// union of every active screen's declaration walked focus-first, plus <see cref="Global"/>, which is
    /// always on. Within the live set, an identical chord bound in two categories resolves to the
    /// higher-priority (deeper) one, so conflicts are prevented only WITHIN a category. The key list
    /// lists the categories in this order.
    /// </summary>
    public enum InputCategory
    {
        /// <summary>Always live, even when focus mode is off (focus toggle, mod menu, key help).</summary>
        Global,
        /// <summary>Screen and menu navigation.</summary>
        UI,
        /// <summary>The island's keys: steps between lands, the scanner.</summary>
        Map,
        /// <summary>Keys live anywhere in a game: continue, undo, the readouts.</summary>
        Game,
    }
}
