# Jagged Ear

A [Spirit Island](https://store.steampowered.com/app/1236720/) mod that makes the game playable by
blind users.

It covers all of single player, including several spirits at once and joining boards by hand. Online
multiplayer is not covered. Expansion content is meant to work, but has only been tested with the
base game.

## Install

There is no release yet. Until there is one, [build it from source](#building-from-source).

The mod says "Jagged Ear loaded", with its version, once the game is up.

## Keys

Press F1, anywhere. It lists the keys that do something right where you are; Enter on a row runs
that key for you.

The basics are a screen reader's: arrows move, Tab and Shift+Tab cycle control groups, Enter
activates, Escape backs out, and typing letters searches the focused group. Ctrl+Shift+A hands
control back to the game and takes it again. Ctrl+Shift+M opens the mod menu. Ctrl+Left and
Ctrl+Right switch review buffers, Ctrl+Up and Ctrl+Down step through one.

On the island, letters move instead of searching: Q, W, E, A, D, Z, X and C go to the neighbouring
land lying that way, S reads the surroundings, and Backspace returns to the last land. The left and
right brackets step through the scanner's lands, with Ctrl they change its category, and Backslash
goes to the land last heard.

Ctrl+Shift+O sets what is spoken of the focused thing: each part can be silenced or reordered.

## Building from source

```
.\setup-bepinex.ps1                                            # once: installs BepInEx into the game
dotnet build JaggedEar.slnx -c Debug                           # builds and deploys into the game
dotnet test src/JaggedEar.Tests/JaggedEar.Tests.csproj         # unit tests
```

Close the game before building. It is found through Steam; if that fails, set `SPIRIT_ISLAND_DIR` to
the folder holding `SpiritIsland.exe`.

Runs on [BepInEx 5](https://github.com/BepInEx/BepInEx) (vendored); speech via
[Prism](https://github.com/ethindp/prism). The architecture and tooling come from
[Guildrun Access](https://github.com/amerikrainian/guildrun-access).
