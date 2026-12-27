# mcs.dll (Mono.CSharp for Unity modding)

The dev server's C# evaluator (`POST /eval`, `POST /wait`). Debug builds only: the host's Release build
does not reference it and `build_release.ps1` does not ship it.

- **What**: `Mono.CSharp` (the Mono C# compiler as a library, with its `Evaluator`), assembly name
  `mcs`, the fork sinai-dev/mcs-unity (https://github.com/sinai-dev/mcs-unity), as built and shipped by
  UnityExplorer (yukieiji/UnityExplorer, `lib/net35/mcs.dll`, commit 47629d47, 2022-04-11).
- **Language**: up to C# 7.2 (`LanguageVersion.Latest` = `V_7_2`): tuples, `out var`, `is T x`
  patterns, local functions, the default literal. Not C# 8 (no switch expressions, no `??=`, no
  nullable reference annotations).
- **Edits over stock Mono.CSharp** (from the fork's README): C# 7 backported to the .NET 3.5 profile,
  no System.Xml dependency, the evaluator imports every member, and access checks are ignored at
  compile time and by the JIT (the generated assembly is marked `corlib_internal`): evaluated code can
  read and write private game members directly.
- **References**: mscorlib 2.0, System, System.Core, and MonoMod.RuntimeDetour (22.3.23.4; BepInEx 5
  ships 22.1.29.1, and Mono binds an unsigned assembly by name, so the loader's copy serves).
- **Replaces**: a stock Mono.CSharp 4.0.30319.17020 that stopped at C# 6.
- **License**: Mono's C# compiler is MIT X11 licensed (https://github.com/mono/mono/tree/main/mcs).
