using System;
using System.Collections.Generic;
using System.Text;

namespace JaggedEar.Core.Strings
{
    /// <summary>
    /// Central table for text the MOD itself authors and speaks (never game content, which is read live
    /// and already localized). Every authored word lives in <see cref="Defaults"/> as a key and its
    /// English value; typed accessors read through the loaded translation, so a lang/&lt;language&gt;.txt
    /// file overrides any value at speak time. Word order lives in "{0}"-style templates, never in code.
    /// Values are spoken by a screen reader: terse, lowercase unless shown otherwise, no decorative
    /// punctuation. Keys follow the wotr-access locale vocabulary (role.*, state.*, nav.*, screen.*).
    /// </summary>
    public static class Strings
    {
        private static KeyValuePair<string, string> D(string key, string value)
            => new KeyValuePair<string, string>(key, value);

        /// <summary>Every authored string, in template order: the key a translation file addresses and
        /// its English default.</summary>
        internal static readonly KeyValuePair<string, string>[] Defaults =
        {
            // Spoken once when the mod finishes loading; {0} = the mod version.
            D("app.loaded", "Jagged Ear {0} loaded"),
            // Spoken at launch instead when the feature module fails to load (the mod is then dead).
            D("app.module_failed", "Jagged Ear features failed to load"),
            // Follows the loaded line when the newest release outranks the running build; {0} = that
            // newer version. Up to date (or ahead, a dev build) stays silent.
            D("app.update_available", "update {0} available"),
            // Spoken when the focus-mode toggle engages / releases our keyboard navigation.
            D("app.focus_on", "navigation on"),
            D("app.focus_off", "navigation off"),

            // Control role words, spoken after the label ("Continue, button").
            D("role.button", "button"),
            D("role.toggle", "toggle"),
            D("role.slider", "slider"),
            D("role.radio button", "radio button"),
            D("role.combo box", "combo box"),
            D("role.tab", "tab"),
            D("role.key binding", "key binding"),
            D("role.item", "item"),
            D("role.heading", "heading"),
            D("role.list", "list"),
            D("role.table", "table"),
            D("role.table", "table"),
            D("role.link", "link"),
            D("role.edit", "edit"),

            // Control states.
            D("state.disabled", "disabled"),
            D("state.selected", "selected"),
            D("state.on", "on"),
            D("state.off", "off"),
            D("state.expanded", "expanded"),
            D("state.collapsed", "collapsed"),
            // A challenge the player has beaten (the game marks it with an icon only).
            D("value.blank", "blank"),
            D("value.space", "space"),
            D("edit.begin", "editing"),
            D("edit.selected", "{0} selected"),
            D("edit.unselected", "{0} unselected"),

            // Navigation feedback. {0} = index, {1} = count.
            D("nav.position", "{0} of {1}"),
            D("nav.no_tooltip", "no description"),
            D("nav.no_details", "no details"),
            // Buffer review (Ctrl plus arrows): the buffer names, the "name: line" readout on switching,
            // and the words when every buffer is empty.
            D("buffer.ui", "control"),
            D("buffer.events", "log"),
            D("buffer.none", "no buffer lines"),
            // {0} = the buffer's name, {1} = its current line.
            D("buffer.line", "{0}: {1}"),
            D("drag.no_target", "nothing to drag"),
            D("delete.no_target", "nothing to remove"),
            D("nav.minimum", "minimum"),
            D("nav.maximum", "maximum"),

            // Type-ahead search. {0} = the typed text.
            D("search.no_match", "no match for {0}"),
            // Said in place of a screen the mod failed to read.
            D("error.screen", "This screen could not be read. The log has the error."),
            D("search.cleared", "search cleared"),

            // Input action labels (for a key-help reader). Short imperative phrases.
            D("bind.ui.up", "Navigate up"),
            D("bind.ui.down", "Navigate down"),
            D("bind.ui.left", "Navigate left"),
            D("bind.ui.right", "Navigate right"),
            D("bind.ui.next", "Next control group"),
            D("bind.ui.prev", "Previous control group"),
            D("bind.ui.activate", "Activate"),
            D("bind.ui.secondary", "Secondary action"),
            D("bind.ui.back", "Back"),
            D("bind.ui.home", "Jump to first"),
            D("bind.ui.end", "Jump to last"),
            D("bind.ui.regionPrev", "Previous section"),
            D("bind.ui.regionNext", "Next section"),
            // Buffer review (Ctrl plus arrows): switch between the review lists, step through one.
            D("bind.buffer.next", "Next buffer"),
            D("bind.buffer.prev", "Previous buffer"),
            D("bind.buffer.line.next", "Next buffer line"),
            D("bind.buffer.line.prev", "Previous buffer line"),
            D("bind.mod.focus", "Toggle navigation"),

            // The role word for a modal dialog context.
            D("role.dialog", "dialog"),

            // The main menu: what the game draws without words.
            D("screen.main_menu", "Main menu"),
            D("menu.quit", "Quit"),
            D("menu.news", "News"),
            D("menu.news.next", "Next news"),
            D("menu.news.prev", "Previous news"),
            D("menu.news.hide", "Hide this news"),
            D("menu.expansions", "Expansions"),

            D("screen.mod_menu", "Jagged Ear"),
            D("mod.settings", "Settings"),
            // The mod menu's list of every key the mod binds, whatever the screen.
            D("mod.key_help", "All keys"),
            D("mod.close", "Close"),
            D("mod.speak_positions", "Speak list positions"),
            D("mod.focus_on_launch", "Keyboard navigation on at launch"),
            // {0} = the key category, one of the three names below.
            D("mod.key_category", "{0} keys"),
            // The key categories of the "All keys" list: live everywhere, on the focused screen, in a run,
            // on the run's map.
            D("mod.category.global", "Global"),
            D("mod.category.ui", "Navigation"),
            D("mod.category.map", "Island"),
            D("mod.category.game", "Game"),
            // Rebinding the mod's keys and buttons, from the key list. A key that is the game's own
            // ({0} = the game's name for its key screen, "Bind Keys").
            D("keys.add_key", "Add key"),
            // An action's reset; read "Reset to default: Ctrl+M" with its default keys.
            D("keys.reset", "Reset to default"),
            D("keys.reset_all", "Reset all keys"),
            D("keys.reset_all.ask", "Reset all keys to their defaults?"),
            D("keys.reset_all.done", "All keys reset"),
            D("keys.yes", "Yes"),
            D("keys.no", "No"),
            D("keys.none", "No keys"),
            D("keys.replace", "Replace"),
            D("keys.remove", "Remove"),
            // {0} = the key or button removed.
            D("keys.removed", "Removed {0}"),
            // Why Remove is unavailable: the action must keep one key and one button.
            D("keys.needed", "the last on its device, cannot be removed"),
            // {0} = the keys after a reset.
            D("keys.reset.done", "Reset to {0}"),
            D("keys.cancelled", "Cancelled"),
            // {0} = the key pressed again in place of itself.
            D("keys.kept", "Kept {0}"),
            // {0} = the key, {1} = the action that has it.
            D("keys.taken", "{0} is already {1}"),
            // {0} = the new key or button.
            D("keys.bound", "Bound to {0}"),
            // The capture's prompt; {0} = the action.
            D("rebind.key", "Press a key for {0}, Escape cancels"),
            // {0} = the new key, {1} = an action of another category that has it too.
            D("rebind.conflict", "{0} is also {1}"),
            D("bind.mod.menu", "Mod menu"),
            // The context-sensitive key help (F1): the keys that do something on this screen, on this
            // control. Enter on a row runs it.
            D("bind.mod.help", "Keys here"),
            D("screen.help", "Keys here"),
            D("help.none", "no keys here"),
            // {0} = what the key does, {1} = the keys bound to it.
            D("help.row", "{0}: {1}"),
            // A jump key's row, by what it lands on here; {0} = that stop's name ("offers", "party").
            D("help.jump_to", "Jump to {0}"),

            // The event settings (mod menu): the list, its toggles, and each kind's name.
            D("event_settings", "Event announcements"),
            D("event_settings.announce", "Announce"),
            D("event_settings.buffer", "Add to buffer"),

            // Event announcements: their groups, then each kind of thing the game's journal records.
            D("event_group.turn", "Turn"),
            D("event_group.invaders", "Invaders"),
            D("event_group.spirits", "Spirits"),
            D("event_group.island", "Island"),
            D("event_group.other", "Other"),
            D("event_kind.phase", "Phases"),
            D("event_kind.invaders", "Explore, build and ravage"),
            D("event_kind.fear", "Fear"),
            D("event_kind.event_card", "Event cards"),
            D("event_kind.power", "Powers used"),
            D("event_kind.growth", "Growth"),
            D("event_kind.cards", "Cards gained, played and moved"),
            D("event_kind.energy", "Energy and elements"),
            D("event_kind.presence", "Presence"),
            D("event_kind.pieces", "Pieces added, moved and removed"),
            D("event_kind.damage", "Damage and destruction"),
            D("event_kind.blight", "Blight"),
            D("event_kind.rule", "Special rules"),
            D("event_kind.message", "Messages"),
            // The game screen's Tab stops.
            D("game.decision", "Decision"),
            D("game.map", "Island"),
            D("game.cards", "Cards"),
            D("game.invaders", "Invaders"),
            D("game.spirits", "Spirits"),
            // {0} = a stop or value, {1} = whose it is, with several spirits.
            D("spirit.of", "{0}, {1}"),
            // {0} = the turn's number, {1} = the phase.
            D("game.turn", "turn {0}, {1}"),
            D("game.no_continue", "cannot go on yet. {0}"),
            D("game.no_undo", "nothing to undo"),
            D("game.undone", "undone"),
            // {0} = the lands or pieces the tutorial lights up.
            D("tutorial.shown", "Highlighted: {0}."),
            // {0} = a fear card, {1} = the terror level it acts at, {2} = its rules there.
            D("event.fear_card", "{0}, terror level {1}: {2}"),

            // Pieces, one and several.
            D("piece.city", "city"),
            D("piece.city.many", "cities"),
            D("piece.town", "town"),
            D("piece.town.many", "towns"),
            D("piece.explorer", "explorer"),
            D("piece.explorer.many", "explorers"),
            D("piece.thief", "thief"),
            D("piece.thief.many", "thieves"),
            D("piece.dahan", "dahan"),
            D("piece.presence", "presence"),
            D("piece.incarna", "incarna"),
            D("piece.blight", "blight"),
            D("piece.beast", "beast"),
            D("piece.beast.many", "beasts"),
            D("piece.wilds", "wilds"),
            D("piece.disease", "disease"),
            D("piece.badlands", "badlands"),
            D("piece.vitality", "vitality"),
            D("piece.strife", "strife"),
            // {0} = a health other than the piece's usual.
            D("piece.health", "at {0} health"),
            D("piece.strifes", "{0} strife"),
            D("piece.of", "of {0}"),
            D("piece.empowered", "empowered"),
            D("piece.face_down", "face down"),
            D("piece.marked", "marked"),

            D("land.jungle", "jungle"),
            D("land.mountain", "mountain"),
            D("land.ocean", "ocean"),
            D("land.sands", "sands"),
            D("land.wetland", "wetland"),
            D("land.coastal", "coastal"),
            D("land.saltdeposits", "salt deposits"),
            D("land.inland", "inland"),
            D("land.no_type", "no terrain"),
            D("land.ocean_of", "{0} ocean"),
            D("land.sacred_site", "sacred site"),
            D("land.sacred_site_of", "sacred site of {0}"),
            D("land.defend", "defend {0}"),
            D("land.isolated", "isolated"),
            // {0} = lands a spirit has made adjacent though they do not touch.
            D("land.linked", "linked to {0}"),
            D("land.marked", "marked {0}"),
            D("land.inner", "inner land"),
            D("land.scenario", "scenario land"),
            D("scan.scenario", "scenario lands"),
            D("part.scenario", "Scenario land"),
            D("land.target", "target"),
            D("land.nothing", "nothing to choose here"),

            D("marker.title", "Mark {0}"),
            D("marker.none", "No marker"),
            D("marker.look", "look"),
            D("marker.good", "good"),
            D("marker.maybe", "maybe"),
            D("marker.help", "help"),
            D("marker.smite", "smite"),

            // What the invaders are to do in a land, this turn and next.
            D("forecast.ravage", "ravage, {0}"),
            D("forecast.ravage.later", "ravage next turn, {0}"),
            D("forecast.build", "build, {0}"),
            D("forecast.build.later", "build next turn, {0}"),
            D("forecast.damage", "{0} damage"),
            D("forecast.destroyed", "loses {0}"),
            D("forecast.added", "adds {0}"),
            D("forecast.cascade", "blight cascades"),

            D("way.n", "north"),
            D("way.ne", "northeast"),
            D("way.e", "east"),
            D("way.se", "southeast"),
            D("way.s", "south"),
            D("way.sw", "southwest"),
            D("way.w", "west"),
            D("way.nw", "northwest"),

            // {0} = the category, {1} = how many lands.
            D("scan.category", "{0}, {1}"),
            // {0} = steps away, {1} = the way.
            D("scan.way", "{0} {1}"),
            D("scan.snap_on", "auto-snap on"),
            D("scan.snap_off", "auto-snap off"),
            D("scan.targets", "targets"),
            D("scan.ravage", "ravage this turn"),
            D("scan.build", "build this turn"),
            D("scan.invaders", "invaders"),
            D("scan.cities", "cities"),
            D("scan.towns", "towns"),
            D("scan.explorers", "explorers"),
            D("scan.dahan", "dahan"),
            D("scan.presence", "presence"),
            D("scan.sacred_sites", "sacred sites"),
            D("scan.blight", "blight"),
            D("scan.tokens", "tokens"),
            D("scan.markers", "markers"),

            D("element.sun", "sun"),
            D("element.moon", "moon"),
            D("element.fire", "fire"),
            D("element.air", "air"),
            D("element.water", "water"),
            D("element.earth", "earth"),
            D("element.plant", "plant"),
            D("element.animal", "animal"),
            D("element.any", "any element"),

            D("power.range", "range {0}"),
            D("power.range_two", "range {0} or {1}"),
            // {0} = the range, {1} = what it is counted from.
            D("power.range_from", "{0} from {1}"),
            D("power.fast", "fast"),
            D("power.slow", "slow"),
            D("power.cost_to_use", "To use: {0}"),
            D("power.met", "met, {0}"),
            D("power.thresholds_met", "{0} of {1} thresholds met"),
            D("power.no_targets", "no targets"),
            D("power.thresholds", "thresholds of {0}"),
            D("power.used", "used"),
            D("power.skipped", "skipped"),
            // {0} = the elements of the thresholds a power is to be used without.
            D("power.skipping", "skipping {0}"),
            // {0} = used or skipped, {1} = the thresholds that changed with it.
            D("power.with_it", "{0}, and with it {1}"),
            D("power.no_skip", "no threshold to skip"),
            // {0} = the game's reason, as a word or two.
            D("power.unusable", "cannot be used, {0}"),
            D("power.where", "target for {0}"),
            D("power.spend", "elements to spend on {0}"),
            D("cost.energy", "{0} energy"),
            D("cost.destroyed_presence", "{0} destroyed presence"),
            D("cost.cards", "{0} power cards"),

            D("card.cost", "cost {0}"),
            D("card.minor", "minor power"),
            D("card.major", "major power"),
            D("card.unique", "unique power"),
            D("card.innate", "innate power"),
            D("cards.hand", "Hand"),
            D("cards.in_play", "In play"),
            D("cards.discard", "Discard"),
            D("cards.set_aside", "Set aside"),
            D("cards.progression", "Power progression"),
            D("cards.elsewhere", "elsewhere"),
            // {0} = the pile, {1} = its cards.
            D("cards.pile", "{0}, {1}"),
            D("cards.none", "no cards"),
            D("cards.usable", "usable"),
            D("cards.not_now", "cannot be used now"),
            D("cards.unplay", "Cards that can be taken back"),
            D("cards.unplay_one", "take back {0}"),

            // {0} = energy now, {1} = per turn.
            D("spirit.energy", "{0} energy, {1} per turn"),
            D("spirit.plays", "{0} card plays left of {1}"),
            D("spirit.elements", "elements: {0}"),
            D("spirit.no_elements", "none"),
            D("spirit.markers", "markers: {0}"),
            D("spirit.taken", "{0} in hand"),
            D("spirit.innate", "Innate powers"),
            D("spirit.rules", "Special rules"),
            D("spirit.growth", "Growth"),

            D("growth.choose", "choose growth"),
            D("growth.option", "growth options"),
            D("growth.undo", "take back growth"),
            D("growth.undo_all", "all of it: {0}"),
            D("growth.used", "used"),
            D("growth.locked", "locked"),
            D("growth.unusable", "unavailable"),

            D("track.energy", "energy"),
            D("track.plays", "card plays"),
            D("track.other", "presence"),
            D("track.energy.title", "Energy track"),
            D("track.plays.title", "Card plays track"),
            D("track.other.title", "Presence track"),
            D("track.covered", "covered"),
            D("track.open", "uncovered"),
            D("track.reclaim", "reclaim one"),
            D("track.nothing", "nothing"),
            D("track.permanent", "an element for good"),
            D("track.energy_value", "{0} energy per turn"),
            D("track.plays_one", "1 card play"),
            D("track.plays_value", "{0} card plays"),
            D("track.plus_energy", "plus {0} energy per turn"),
            D("track.plus_plays", "plus {0} card plays"),
            D("track.impending_energy", "{0} energy per turn for impending cards"),
            D("track.impending_plays", "plus {0} impending card plays"),
            D("track.pay_for_card", "pay {0} energy to gain a power card"),
            D("track.once", "gain {0} energy once"),
            // {0} = the track, {1} = the space.
            D("track.from", "{0} track, {1}"),
            D("presence.destroyed", "destroyed presence"),
            D("presence.gain", "gain {0}"),
            D("presence.add_to", "add presence from {0} track to"),
            D("presence.reposition", "Reposition on Island"),
            D("presence.move", "move {0} from {1}"),
            D("presence.move_one", "move 1 of {0} from {1}"),
            D("presence.move_to", "{0} to"),

            D("blight.healthy", "Healthy island"),
            D("blight.per_board", "blight per board: {0}"),
            D("blight.now", "healthy island, {0} blight left"),
            D("blight.blighted", "blighted island, {0} blight left"),
            // {0} = fear generated, {1} = needed for a card, {2} = cards earned and waiting.
            D("fear.now", "fear {0} of {1}, {2} fear cards earned"),
            D("fear.won", "terror victory"),
            D("fear.level", "terror level {0}"),
            D("fear.at_level", "terror level {0}: {1}"),
            D("fear.until", "{0} fear cards to terror level {1}"),
            D("fear.deck", "{0} fear cards to victory"),
            D("fear.victory", "to win: {0}"),
            D("victory.noexplorers", "no explorers"),
            D("victory.notowns", "no towns"),
            D("victory.nocities", "no cities"),

            D("invaders.unknown", "unknown stage {0} card"),
            D("invaders.and", " and "),
            // {0} = the lands, {1} = the stage.
            D("invaders.card", "{0}, stage {1}"),
            D("invaders.escalation", "{0}, escalation"),
            D("invaders.none", "none"),
            D("invaders.slot.ravage", "ravage: {0}"),
            D("invaders.slot.build", "build: {0}"),
            D("invaders.slot.extra", "also: {0}"),
            D("invaders.slot.explore", "explore: {0}, {1} cards left"),
            D("invaders.discard", "discarded: {0}"),
            D("adversary.at", "level {0}"),
            // {0} = the level, {1} = its title, {2} = its rules.
            D("adversary.level", "level {0}, {1}: {2}"),

            D("decision.actions", "other actions"),
            D("decision.finish", "Finish"),
            // {0} = what is done, {1} = how many so far, {2} = the most.
            D("decision.finish_count", "{0}, {1} of {2}"),
            // {0} = the most pieces that can be chosen, all chosen.
            D("decision.full", "{0} is the most"),
            D("decision.push", "Push"),
            D("decision.gather", "Gather"),
            D("decision.damage", "Deal damage"),
            D("decision.push_from", "push {0} from {1}"),
            D("decision.gather_into", "gather {0} into {1}"),
            // {0} = what is asked, {1}, {2} = how many.
            D("decision.exactly", "{0}, {1}"),
            D("decision.up_to", "{0}, up to {1}"),
            D("decision.between", "{0}, {1} to {2}"),
            D("decision.cancel", "Cancel"),
            D("decision.cancelled", "cancelled"),
            D("decision.piece_types", "choose what the pieces count as"),
            // {0} = the piece, {1} = a kind it can count as.
            D("decision.counts_as", "{0} as {1}"),
            // An amount, choice or destination taken back.
            D("choice.none", "none"),
            D("choice.unavailable", "Unavailable"),
            D("choice.chosen", "{0} chosen"),
            D("push.to", "to {0}"),
            D("push.where", "push {0} to"),
            D("damage.deal", "deal {0} damage"),
            D("damage.in", "deal {0} damage in {1}"),
            D("damage.at_least", "{0}, at least {1}"),
            D("damage.health", "{0} health"),
            D("damage.on", "{0} damage"),
            D("board.name", "board {0}"),
            // {0} = the board, {1} = the side's number.
            D("board.side", "{0} side {1}"),
            // {0} = the new board's side, {1} = the one it goes against.
            D("board.join", "{0} against {1}"),

            D("readout.land", "Lands"),
            D("readout.power", "Power cards"),
            D("readout.innate", "Innate powers"),
            D("readout.card", "Other cards"),
            D("readout.spirit", "Spirits"),
            D("part.name", "Name"),
            D("part.target", "Target"),
            D("part.invaders", "Invaders"),
            D("part.dahan", "Dahan"),
            D("part.presence", "Presence"),
            D("part.sacred_site", "Sacred site"),
            D("part.blight", "Blight"),
            D("part.tokens", "Tokens"),
            D("part.defend", "Defend"),
            D("part.isolated", "Isolated"),
            D("part.linked", "Lands a spirit has linked"),
            D("part.ravage", "Ravage this turn"),
            D("part.build", "Build this turn"),
            D("part.marker", "Your marker"),
            D("part.coastal", "Coastal or inland"),
            D("part.effects", "Effects in play"),
            D("part.ravage_later", "Ravage next turn"),
            D("part.build_later", "Build next turn"),
            D("part.state", "State"),
            D("part.cost", "Cost"),
            D("part.speed", "Speed"),
            D("part.elements", "Elements"),
            D("part.reach", "Range and target"),
            D("part.type", "Kind of power"),
            D("part.effect", "Rules"),
            D("part.thresholds", "Elemental thresholds"),
            D("part.met", "Thresholds met"),
            D("part.energy", "Energy"),
            D("part.plays", "Card plays"),
            D("part.lands", "Lands with presence"),

            D("bind.map.n", "Land to the north"),
            D("bind.map.ne", "Land to the northeast"),
            D("bind.map.e", "Land to the east"),
            D("bind.map.se", "Land to the southeast"),
            D("bind.map.s", "Land to the south"),
            D("bind.map.sw", "Land to the southwest"),
            D("bind.map.w", "Land to the west"),
            D("bind.map.nw", "Land to the northwest"),
            D("bind.map.around", "Neighbouring lands"),
            D("bind.map.back", "Back to the last land"),
            D("bind.map.marker", "Mark this land"),
            D("bind.map.board.next", "Next board"),
            D("bind.map.board.prev", "Previous board"),
            D("bind.map.land", "Land {0} of this board"),
            D("bind.scan.next", "Next land in the category"),
            D("bind.scan.prev", "Previous land in the category"),
            D("bind.scan.category.next", "Next category"),
            D("bind.scan.category.prev", "Previous category"),
            D("bind.scan.go", "Go to the land last heard"),
            D("bind.scan.snap", "Toggle auto-snap"),
            D("bind.game.menu", "Game menu"),
            D("bind.game.continue", "Continue"),
            D("bind.game.undo", "Undo"),
            D("bind.game.decision", "What is asked"),
            D("bind.game.turn", "Turn and phase"),
            D("bind.game.fear", "Fear and terror level"),
            D("bind.game.blight", "Blight"),
            D("bind.game.invaders", "Invader cards"),
            D("bind.game.elements", "Elements"),
            D("bind.game.energy", "Energy and card plays"),
            D("bind.game.spirit.next", "Next spirit"),
            D("bind.game.spirit.prev", "Previous spirit"),
            D("bind.jump.decision", "Jump to the decision"),
            D("bind.jump.map", "Jump to the island"),
            D("bind.jump.cards", "Jump to the cards"),
            D("bind.jump.spirit", "Jump to the spirit"),
            D("bind.jump.invaders", "Jump to the invaders"),
            // Setting up a game.
            D("screen.new_game", "New game"),
            D("setup.island", "Island"),
            D("setup.add_board", "Add a board"),
            D("setup.default_layout", "Join the boards the usual way"),
            // {0} = the game's name for the order.
            D("setup.sort", "Spirits in order: {0}"),
            D("setup.board_warning", "These boards are not recommended together"),
            D("setup.challenge", "Challenge"),
            D("setup.adversary", "Adversary"),
            D("setup.supporting", "Supporting adversary"),
            D("setup.scenario", "Scenario"),
            D("setup.level", "Level"),
            D("setup.base_level", "base"),
            D("setup.none", "none"),
            D("setup.reduced", "reduced by the play options"),
            D("setup.start", "Start game"),
            D("setup.no_spirit", "no spirit"),
            D("setup.progression_on", "power progression"),
            D("setup.progression_use", "Use power progression"),
            D("setup.progression_stop", "Stop using power progression"),
            D("setup.read_spirit", "Read this spirit"),
            D("setup.change_spirit", "Change spirit"),
            D("setup.choose_spirit", "Choose a spirit"),
            D("setup.aspect", "Aspect"),
            D("setup.no_aspect", "no aspect"),
            D("setup.move", "Join elsewhere"),
            D("setup.rotate", "Rotate"),
            D("setup.remove", "Remove this board"),
            D("setup.spirit_for", "Spirit for {0}"),
            D("setup.swap", "changes places, {0}"),
            D("setup.needs", "needs {0}"),
            D("setup.needs_expansion", "needs an expansion"),
            D("setup.expansion", "an expansion"),
            D("setup.no_join", "no way to join it there"),
            D("setup.join", "Join {0} by"),
            D("setup.also", "also {0}"),
            // {0} = a side, {1} = its lands' numbers.
            D("board.side_lands", "{0}, lands {1}"),

            // A spirit read outside a game.
            D("sheet.about", "About"),
            D("sheet.complexity", "{0} complexity"),
            D("sheet.strengths", "out of 100: offense {0}, control {1}, fear {2}, defense {3}, utility {4}"),
            D("sheet.play_style", "Play style: {0}"),
            D("sheet.setup", "Setup: {0}"),
            // The menu's other screens.
            D("screen.how_to_play", "How to Play"),
            D("screen.card_library", "Card Library"),
            D("screen.credits", "Credits"),
            D("screen.options", "Options"),
            D("help_page.picture", "Picture: {0}"),
            D("cost.is", "cost {0}"),
            D("help_page.next", "Next page"),
            D("help_page.previous", "Previous page"),
            D("help_page.sections", "Sections"),
            D("library.sections", "Sections"),
            D("stats.loading", "Loading"),
            D("options.sound", "Sound"),
            D("options.game", "Game"),
            D("options.animation", "Animation"),
            D("options.display", "Display"),
            D("options.experience", "Experience Level"),
            D("options.board_style", "Board Style"),
            D("options.playmat", "Playmat"),
            D("options.default", "Default"),
            // {0} = an option, {1} = its value.
            D("options.pair", "{0}, {1}"),
            // {0}, {1} = what the two ends of a slider mean.
            D("options.ends", "{0} to {1}"),
            D("sheet.aspect", "Aspect: {0}"),
            D("end.victory", "Victory"),
            D("end.defeat", "Defeat"),
            D("end.score", "score {0}, difficulty {1}, turn {2}"),
            D("end.statistics", "Statistics"),

            // The decks and their discards. {0} = how many cards.
            D("deck.minor", "minor powers: {0} in the deck"),
            D("deck.minor.discard", "{0} minor powers discarded"),
            D("deck.major", "major powers: {0} in the deck"),
            D("deck.major.discard", "{0} major powers discarded"),
            D("deck.fear.discard", "{0} fear cards discarded"),
            D("deck.event", "events: {0} in the deck"),
            D("deck.event.discard", "{0} events discarded"),
            // What is spoken: the readouts' settings.
            D("readouts", "What is spoken"),
            D("readout.nothing", "nothing here has parts to set"),
            D("readout.reset", "Reset to default"),
            D("readout.reset_done", "reset"),
            D("part.speak", "Speak"),
            D("part.buffer", "In the buffer"),
            D("part.shorten", "In short"),
            D("part.earlier", "Move earlier"),
            D("part.later", "Move later"),
            D("part.first", "first"),
            // {0} = the part it now follows.
            D("part.after", "after {0}"),
            D("part.spoken", "spoken"),
            D("part.buffer_only", "buffer only"),
            D("part.not_in_buffer", "not in the buffer"),
            D("part.hidden", "hidden"),
            D("part.short", "in short"),
            D("bind.mod.readout", "Set what is spoken of this"),
            D("land.invader", "1 invader"),
            D("land.invaders", "{0} invaders"),
            D("spirit.plays_left", "{0} card plays left"),
        };

        private static readonly Dictionary<string, string> _defaults = BuildDefaults();
        private static Dictionary<string, string> _overrides = new Dictionary<string, string>();

        private static Dictionary<string, string> BuildDefaults()
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in Defaults) d[kv.Key] = kv.Value;
            return d;
        }

        /// <summary>The value for a key: the loaded translation, else the English default, else the
        /// key itself (a missing key is then audible rather than silent).</summary>
        public static string Get(string key)
        {
            if (_overrides.TryGetValue(key, out var o)) return o;
            if (_defaults.TryGetValue(key, out var v)) return v;
            CoreLog.Warning("Strings: missing key " + key);
            return key;
        }

        /// <summary>Whether a key exists in the defaults (for optional lookups like role words).</summary>
        public static bool Has(string key) => _defaults.ContainsKey(key) || _overrides.ContainsKey(key);

        /// <summary>The value for a key with "{0}"-style slots filled.</summary>
        public static string F(string key, params object[] args)
        {
            string template = Get(key);
            try { return string.Format(template, args); }
            catch (FormatException e)
            {
                CoreLog.Warning("Strings: " + key + " does not fit its arguments: " + e.Message);
                return template;
            }
        }

        /// <summary>Install a translation, replacing any previous one whole (a language switch never
        /// blends two files): "key=value" lines split at the first '=' ("#" comments and blanks
        /// ignored, a written-out "\n" a line break); missing keys fall back to English. Pass null to
        /// return to the defaults. What the file got wrong is set aside, never applied, and comes
        /// back in the report for the caller to log: a line without a key, a key this table does not
        /// define (a typo, a file for a newer mod), an empty value (it would silence information), a
        /// value with a slot its English has not ("{2}" where the code fills two: the line would be
        /// spoken as the raw template).</summary>
        public static TranslationReport LoadTranslation(IEnumerable<string> lines)
        {
            var report = new TranslationReport();
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            if (lines != null)
            {
                int n = 0;
                foreach (var raw in lines)
                {
                    n++;
                    if (raw == null) continue;
                    string line = raw.Trim().TrimStart('\uFEFF');
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) { report.Malformed.Add(n); continue; }
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
                    if (!_defaults.TryGetValue(key, out var english)) { report.UnknownKeys.Add(key); continue; }
                    if (value.Length == 0) { report.EmptyKeys.Add(key); continue; }
                    if (!SlotsFit(value, english)) { report.BadSlots.Add(key); continue; }
                    map[key] = value;
                }
            }
            _overrides = map;
            report.Applied = map.Count;
            return report;
        }

        // Whether a translated template formats with the arguments its English takes: every "{n}" of
        // it one the English has, and the braces well formed.
        public static bool SlotsFit(string value, string english)
        {
            int max = -1;
            foreach (int slot in Slots(english)) if (slot > max) max = slot;
            try { string.Format(value, new object[Math.Max(max + 1, 0)]); }
            catch (FormatException) { return false; }
            return true;
        }

        /// <summary>The "{n}" slots a template uses, for the translation checks.</summary>
        public static HashSet<int> Slots(string template)
        {
            var slots = new HashSet<int>();
            if (template == null) return slots;
            for (int i = 0; i < template.Length - 2; i++)
            {
                if (template[i] != '{' || !char.IsDigit(template[i + 1])) continue;
                int j = i + 1, slot = 0;
                while (j < template.Length && char.IsDigit(template[j])) slot = slot * 10 + (template[j++] - '0');
                if (j < template.Length && (template[j] == '}' || template[j] == ':' || template[j] == ',')) slots.Add(slot);
            }
            return slots;
        }

        /// <summary>Every key of the table, in template order (the translation tests walk it).</summary>
        public static IEnumerable<string> Keys
        {
            get { foreach (var kv in Defaults) yield return kv.Key; }
        }

        /// <summary>A key's English default, or null.</summary>
        public static string Default(string key) => _defaults.TryGetValue(key, out var v) ? v : null;

        private const string TemplateHeader =
            "# Jagged Ear: the words the mod itself speaks (the game's own text is the game's).\n" +
            "# This file is the template, generated from the mod's strings table: copy it to\n" +
            "# <language>.txt and translate the values. key=value, one per line; keep every {0} slot (their\n" +
            "# order is free); a missing key is spoken in English.\n";

        /// <summary>The translator template (lang/en.txt): every key with its English default, one per
        /// line, under a header that tells a translator what to do with it.</summary>
        public static string DumpTemplate()
        {
            var sb = new StringBuilder();
            sb.Append(TemplateHeader);
            foreach (var kv in Defaults)
                sb.Append(kv.Key).Append('=').Append(kv.Value.Replace("\n", "\\n")).Append('\n');
            return sb.ToString();
        }

        // ---- typed accessors ----

        public static string ModLoaded(string version) => F("app.loaded", version);
        public static string ModuleFailed => Get("app.module_failed");
        public static string UpdateAvailable(string version) => F("app.update_available", version);
        public static string FocusOn => Get("app.focus_on");
        public static string FocusOff => Get("app.focus_off");

        /// <summary>The role word for a control type key ("button" -> "button"); null when none.</summary>
        public static string Role(string word) => Has("role." + word) ? Get("role." + word) : null;
        public static string RoleTable => Get("role.table");
        public static string RoleList => Get("role.list");
        public static string RoleHeading => Get("role.heading");

        public static string StateDisabled => Get("state.disabled");
        public static string StateSelected => Get("state.selected");
        public static string StateOn => Get("state.on");
        public static string StateOff => Get("state.off");
        public static string ExpandedState(bool expanded) => Get(expanded ? "state.expanded" : "state.collapsed");
        public static string ValueBlank => Get("value.blank");
        public static string ValueSpace => Get("value.space");
        public static string EditBegin => Get("edit.begin");
        public static string EditSelected(string text) => F("edit.selected", text);
        public static string EditUnselected(string text) => F("edit.unselected", text);

        public static string Position(int index, int count) => F("nav.position", index, count);
        public static string NoTooltip => Get("nav.no_tooltip");
        public static string NoDetails => Get("nav.no_details");
        public static string BufferUi => Get("buffer.ui");
        public static string BufferEvents => Get("buffer.events");
        public static string BufferNone => Get("buffer.none");
        public static string BufferLine(string name, string line) => F("buffer.line", name, line);
        public static string NoDragTarget => Get("drag.no_target");
        public static string NoDeleteTarget => Get("delete.no_target");
        public static string Minimum => Get("nav.minimum");
        public static string Maximum => Get("nav.maximum");

        public static string SearchNoMatch(string text) => F("search.no_match", text);
        public static string SearchCleared => Get("search.cleared");

        /// <summary>The spoken label of an input action ("bind.ui.down" -> "Navigate down"); a numbered
        /// action's from its kind's entry ("battle.card.3" -> "bind.battle.card" with 3: "Read card 3");
        /// the registration label when no entry exists.</summary>
        public static string BindLabel(string actionKey, string fallback)
        {
            if (Has("bind." + actionKey)) return Get("bind." + actionKey);
            int dot = actionKey.LastIndexOf('.');
            if (dot > 0 && int.TryParse(actionKey.Substring(dot + 1), out int n) && Has("bind." + actionKey.Substring(0, dot)))
                return F("bind." + actionKey.Substring(0, dot), n);
            return fallback;
        }

        public static string RoleDialog => Get("role.dialog");

        public static string ScreenMainMenu => Get("screen.main_menu");
        public static string MenuQuit => Get("menu.quit");
        public static string MenuNews => Get("menu.news");
        public static string MenuNewsNext => Get("menu.news.next");
        public static string MenuNewsPrev => Get("menu.news.prev");
        public static string MenuNewsHide => Get("menu.news.hide");
        public static string MenuExpansions => Get("menu.expansions");

        public static string ScreenModMenu => Get("screen.mod_menu");
        public static string ModSettings => Get("mod.settings");
        public static string ModKeyHelp => Get("mod.key_help");
        public static string ModClose => Get("mod.close");
        public static string ModSpeakPositions => Get("mod.speak_positions");
        public static string ModFocusOnLaunch => Get("mod.focus_on_launch");
        public static string ModKeyCategory(string category)
        {
            string name = "mod.category." + (category ?? "").ToLowerInvariant();
            return F("mod.key_category", Has(name) ? Get(name) : category);
        }

        public static string ScreenHelp => Get("screen.help");
        public static string HelpNone => Get("help.none");
        public static string HelpRow(string label, string keys) => F("help.row", label, keys);
        public static string KeysAddKey => Get("keys.add_key");
        public static string KeysReset => Get("keys.reset");
        public static string KeysResetAll => Get("keys.reset_all");
        public static string KeysResetAllAsk => Get("keys.reset_all.ask");
        public static string KeysResetAllDone => Get("keys.reset_all.done");
        public static string KeysYes => Get("keys.yes");
        public static string KeysNo => Get("keys.no");
        public static string KeysNone => Get("keys.none");
        public static string KeysReplace => Get("keys.replace");
        public static string KeysRemove => Get("keys.remove");
        public static string KeysRemoved(string key) => F("keys.removed", key);
        public static string KeysNeeded => Get("keys.needed");
        public static string KeysResetDone(string keys) => F("keys.reset.done", keys);
        public static string KeysCancelled => Get("keys.cancelled");
        public static string KeysKept(string key) => F("keys.kept", key);
        public static string KeysTaken(string key, string action) => F("keys.taken", key, action);
        public static string KeysBound(string key) => F("keys.bound", key);
        public static string RebindKey(string action) => F("rebind.key", action);
        public static string RebindConflict(string key, string other) => F("rebind.conflict", key, other);
        public static string JumpTo(string stop) => F("help.jump_to", stop);

        public static string EventSettings => Get("event_settings");
        public static string EventAnnounce => Get("event_settings.announce");
        public static string EventBuffer => Get("event_settings.buffer");
        public static string EventGroup(string group) => Get("event_group." + (group ?? "").ToLowerInvariant());
    }
}
