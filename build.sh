#!/usr/bin/env bash
set -euo pipefail

GAME_DIR="${1:-${GAME_DIR:-}}"
if [[ -z "${GAME_DIR}" ]]; then
  echo "Usage: ./build.sh /path/to/Magicraft"
  exit 1
fi

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
dotnet build "$ROOT/mod/MagicraftModMenu.csproj" -c Release -p:GameDir="$GAME_DIR"

DLL="$ROOT/mod/bin/Release/netstandard2.1/MagicraftModMenu.dll"
mkdir -p "$GAME_DIR/BepInEx/Plugins"
cp -f "$DLL" "$GAME_DIR/BepInEx/Plugins/"
echo "Installed: $GAME_DIR/BepInEx/Plugins/MagicraftModMenu.dll"
