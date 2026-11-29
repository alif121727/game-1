#!/usr/bin/env bash
set -euo pipefail

GAME_DIR="${1:-${GAME_DIR:-}}"
if [[ -z "${GAME_DIR}" ]]; then
  echo "Usage: ./verify.sh /path/to/Magicraft"
  exit 1
fi

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
dotnet run --project "$ROOT/tools/ApiCheck" -c Release -- "$GAME_DIR/Magicraft_Data/Managed/Assembly-CSharp.dll"
