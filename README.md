# Jagged Ear

A [Spirit Island](https://store.steampowered.com/app/1236720/) mod that makes the game playable by
blind users.

## Install

There is no release yet. Until there is one, [build it from source](#building-from-source).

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

## Building from source

```
.\setup-bepinex.ps1                                            # once: installs BepInEx into the game
dotnet build JaggedEar.slnx -c Debug                           # builds and deploys into the game
dotnet test src/JaggedEar.Tests/JaggedEar.Tests.csproj         # unit tests
```

Runs on [BepInEx 5](https://github.com/BepInEx/BepInEx) (vendored); speech via
[Prism](https://github.com/ethindp/prism). The architecture and tooling come from
[Guildrun Access](https://github.com/amerikrainian/guildrun-access).
