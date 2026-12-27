"""Shared helpers for the tools: where Spirit Island and the decompiled reference live.

The game directory resolves in order: SPIRIT_ISLAND_DIR, Steam's library from the registry, then the
default install path. Standard library only.
"""
from __future__ import annotations

import os
import re
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
GAME_REF = REPO / "game"
DECOMPILED = GAME_REF / "decompiled"
VERSION_JSON = GAME_REF / "version.json"
STEAM_APP_ID = "1236720"
GAME_FOLDER = "Spirit Island"
GAME_EXE = "SpiritIsland.exe"
WINDOW_TITLE = "Spirit Island"
DEV_URL = os.environ.get("JAE_DEV_URL", "http://127.0.0.1:" + os.environ.get("JAE_DEV_PORT", "8779"))


def game_dir() -> Path:
    env = os.environ.get("SPIRIT_ISLAND_DIR")
    if env:
        if Path(env).is_dir():
            return Path(env)
        sys.exit(f"SPIRIT_ISLAND_DIR is not a folder: {env}")
    candidates = []
    try:
        import winreg

        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Valve\Steam") as key:
            candidates.append(Path(winreg.QueryValueEx(key, "SteamPath")[0]))
    except OSError:
        pass
    candidates.append(Path(r"C:\Program Files (x86)\Steam"))
    for steam in candidates:
        game = steam / "steamapps" / "common" / GAME_FOLDER
        if game.is_dir():
            return game
    sys.exit("Spirit Island not found: set SPIRIT_ISLAND_DIR")


def managed_dir(game: Path) -> Path:
    return game / "SpiritIsland_Data" / "Managed"


def steam_build_id(game: Path) -> str | None:
    manifest = game.parents[1] / f"appmanifest_{STEAM_APP_ID}.acf"
    try:
        text = manifest.read_text(encoding="utf-8", errors="replace")
    except OSError:
        return None
    m = re.search(r'"buildid"\s+"(\d+)"', text)
    return m.group(1) if m else None
