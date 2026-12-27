# JaggedEar: accessibility mod for Spirit Island

Screen-reader mod for blind players of Handelabra's Spirit Island. Speech is the only interface: a silent
failure is invisible to the player, so every catch logs, and nothing caches game state. The architecture is
guildrun_access's, by way of monster_traina11y2 (the same Unity and BepInEx 5); what is spoken and how
follows wildermouth. Look there first for a pattern.

## 1. Scope (user decisions)
- All of single player: every screen, every mechanic the game has, several spirits at once, joining boards
  by hand. Online multiplayer is not covered.
- Speech before sounds. English only: the game has no translation system.
- Each fact about a land, piece, card or power is to be a named part the player can silence, reorder and
  reword (wildermouth's `Parts` / `PartOrder`); each event kind has its speak and log toggles.
- The island: Q W E A D Z X C to the neighbouring land lying that way, a list when several do, Backspace
  back, S the surroundings; a scanner with categories.
- Push, gather and damage resolve in a list per decision, identical pieces grouped.

## 2. Game facts
- Unity 2022.3.62f3, **Mono**. Steam app 1236720. The UI is `MainAssembly.dll`
  (`Handelabra.SpiritIsland.View`), the rules `SpiritIslandEngine.dll`; both referenced publicized.
- `game/decompiled/<assembly>` is the reference (gitignored; `tools/python/dump_game.py`). Card, spirit and
  board data are the JSON files beside the engine's source.
- A decision is an `Activation` with an `ActivationView`; choices end in `ActivationView.IntendActivation`.
  Some views do work first (`ContinueActivationView`'s warnings, a power's elements): go through those.
- `Journal.GetDisplayText` words what happened. Text carries `{Presence}` tokens, drawn as sprites by
  `TextHelper.ReplaceTemplates`.
- Each scene has a `ViewController` on a root object; Options is a modal scene over the one beneath.
- A dialog's panel is itself a Button, to catch clicks (`WidgetWalk.IsBackdrop`).
- The visible Quit button quits at once; Escape asks first.
- The developer's account owns the base game alone (2026-12-26): expansion content is untested live.

## 3. Architecture
- `JaggedEar.Contracts` and the host `JaggedEar`: permanent, a change needs the game closed.
- `JaggedEar.Core` (engine-free, tested) and `JaggedEar.Module` (game-facing): hot-reloaded as renamed
  assemblies. No MonoBehaviours in the module; every game event unsubscribed in Dispose.
- `UI/FocusMode`: silences the game's keys. `PressBack` presses the game's Escape: all its screens share
  one back stack (`MenuController.ShouldGoBack`).
- `Interop/Views`: the live view controllers, gathered on scene changes. No scene searches elsewhere, but
  for `GenericScreen`, the fallback for whatever has no screen yet.
- `Screens/PopupScreen`: the base for a popup over a screen.
- `Table/`: the game's things in words (lands, pieces, cards, spirits, invaders) as `Fact`s; `Nodes.Of` is
  the one node of any of them, `Readouts` declares each kind's parts and which are quiet or shortenable.
- `Decisions/`: one adapter per `Activation` type, listed in `Open`; an unknown type logs an error. `Rank`
  orders them (0 a question just put, 4 the way on, 5 what can be taken back). `Aim` is the second step of
  a two-step choice (a power's target). Multi-piece choices keep a draft until Finish.
- `Screens/Game/`: the table. `JournalWatch` speaks the game's journal once it has settled.
- A screen that fails to build says so aloud (`error.screen`); `CoreLog.Once` for per-frame errors.

## 4. Build and test
```
.\setup-bepinex.ps1                       # once
dotnet build JaggedEar.slnx               # everything; deploys (game closed)
dotnet build src/JaggedEar.Module/JaggedEar.Module.csproj    # then dev.py reload
dotnet test src/JaggedEar.Tests/JaggedEar.Tests.csproj
uv run --no-project python tools/python/dev.py launch|reload|nav|input|speech|log|gui|eval|kill
```
The dev server is on 127.0.0.1:8779, Debug builds only. `/eval` is Mono.CSharp (third_party/monocsharp):
C# 7.2, private members readable. Read a handler before pressing it through the driver: never Quit, a
purchase or a link. Test games may write statistics (user: fine), not a leftover save.

## 5. Rules
- All speech through `Speech.Say`; every mod-authored word in `Core/Strings/Strings.cs`.
- Never reword rules text. The game's mouse instructions ("Click and drag") become short prompts.
- Distinguishing word first, no hints, no fluff, never less information.
- 0 build warnings.
- A screen is built ten times a second and the game's garbage collector stops it for an eighth of a second: a
  `Build` makes no texts and no readouts, only what will (`LazyParts`). A key's work stays under a frame, 16 ms.

## 6. Screens
All have their own: main menu and popups, new game (with joining boards), the game, its popups, the
tutorial, end of game, Options, How to Play, Card Library, Statistics, Credits, mod menu and its settings.
`GenericScreen` is left for what a later version adds. The tutorial's mouse talk is reworded by the rules in
`Core/Text/TutorialText`; its "open the discard pile / fear deck" steps are met by reading those lines.
How to Play's is reworded by those in `Core/Text/RulebookMouse`, line by line, after `RulebookText`.
Backspace on a power opens its thresholds (`ThresholdScreen`), to skip any for that use.
Backspace on a board of the New Game screen opens it as the map (`BoardMapScreen`, on the game's `MapSection`
and `Scanner`); its ways are those of the game to come, the boards laid out by the game's own code (`Boards.Places`).
Neighbours are asked for pair by pair (`Lands.Neighbours`), never by `GetAdjacentIslandLocations(null)`: the engine
caches that answer whoever asks, and its rules would then miss Finder of Paths Unseen's links.
Dev games can unlock achievements even with reduced difficulty: do not stage a win.
Untested live for want of the expansions: events, tokens, aspects, archipelago joins, two adversaries,
Second Wave, `ChooseElements`, `ChoosePieceTypes`, `SetAdjacency`, `AddNewBoard`, element spending.
