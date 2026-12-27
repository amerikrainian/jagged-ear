"""Decompile the game's own assemblies into game/decompiled/<assembly> (gitignored, never committed).

    uv run --no-project python tools/python/dump_game.py

Spirit Island is a Mono game, so ilspycmd (`dotnet tool install -g ilspycmd`) recovers whole method
bodies. The assemblies are decompiled in parallel into game/decompiled.new, which replaces
game/decompiled only when all succeed; the replaced copy is kept as game/decompiled.prev for diffing
after a game update. game/version.json records the Steam build id.
"""
from __future__ import annotations

import json
import shutil
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import gamelib

ASSEMBLIES = ("MainAssembly", "SpiritIslandEngine", "EngineCommon", "Assembly-CSharp", "ParseAssembly",
              "TSTableView", "TaskInvoker", "UnityUIExtensions")


def decompile(ilspy: str, managed: Path, name: str, out: Path) -> str | None:
    out.mkdir(parents=True)
    r = subprocess.run([ilspy, "-p", "-o", str(out), str(managed / f"{name}.dll"), "-r", str(managed)],
                       capture_output=True, text=True, encoding="utf-8", errors="replace")
    return None if r.returncode == 0 else f"{name} failed:\n{r.stdout}{r.stderr}"


def rename(src: Path, dst: Path) -> None:
    """Rename a folder, retrying while a virus scanner or indexer still holds its fresh files."""
    for attempt in range(20):
        try:
            src.rename(dst)
            return
        except PermissionError:
            if attempt == 19:
                raise
            time.sleep(0.5)


def main() -> int:
    ilspy = shutil.which("ilspycmd")
    if not ilspy:
        sys.exit("ilspycmd not found: dotnet tool install -g ilspycmd")
    game = gamelib.game_dir()
    managed = gamelib.managed_dir(game)
    new = gamelib.GAME_REF / "decompiled.new"
    prev = gamelib.GAME_REF / "decompiled.prev"
    shutil.rmtree(new, ignore_errors=True)
    with ThreadPoolExecutor(4) as pool:
        errors = [e for e in pool.map(lambda n: decompile(ilspy, managed, n, new / n), ASSEMBLIES) if e]
    if errors:
        sys.exit("\n".join(errors))
    if gamelib.DECOMPILED.exists():
        shutil.rmtree(prev, ignore_errors=True)
        rename(gamelib.DECOMPILED, prev)
    rename(new, gamelib.DECOMPILED)
    build = gamelib.steam_build_id(game)
    gamelib.VERSION_JSON.write_text(json.dumps({"steam_build_id": build}, indent=2) + "\n", encoding="utf-8")
    for name in ASSEMBLIES:
        print(f"{sum(1 for _ in (gamelib.DECOMPILED / name).rglob('*.cs'))} files in {gamelib.DECOMPILED / name}")
    print("steam build", build)
    return 0


if __name__ == "__main__":
    sys.exit(main())
