#!/usr/bin/env bash
# What can be checked without the editor.
# Usage: ./check.sh [all|test|check|editor|whitelist|razor|engine|skafinity]
#
# Nothing here builds the game: the s&box editor owns that build. `check`
# type-checks the same sources against the engine's own assemblies, which `engine` produces from a
# public sbox-public checkout (docs/checking.md).
set -euo pipefail
cd "$(dirname "$0")"
T="$HOME/.local/share/toolchains"
export DOTNET_ROOT="$T/dotnet11" PATH="$T/dotnet11:$PATH"

SBOX_SRC="${SBOX_SRC:-../sbox-public}"
# Absolute: it is passed to projects in other directories, where a relative path means elsewhere.
SBOX_MANAGED="$(cd "${SBOX_MANAGED:-$SBOX_SRC/game/bin/managed}" 2>/dev/null && pwd || echo "${SBOX_MANAGED:-$SBOX_SRC/game/bin/managed}")"

# The managed engine, from a public sbox-public checkout: the native half comes down as prebuilt
# artifacts, so this works off Windows. Minutes, and only needed again when that checkout moves.
engine() {
  [ -f "$SBOX_SRC/engine/Tools/SboxBuild/SboxBuild.csproj" ] || {
    echo "no sbox-public checkout at $SBOX_SRC; set SBOX_SRC" >&2; exit 2; }
  ( cd "$SBOX_SRC" && dotnet run --project ./engine/Tools/SboxBuild/SboxBuild.csproj -- build --skip-native )
}

have_engine() { [ -f "$SBOX_MANAGED/Sandbox.Engine.dll" ]; }

# s&box's Razor dialect is laxer than the Razor SDK's, so the check compiles what the engine
# generates rather than what the SDK would.
razor() {
  have_engine || { echo "no managed engine at $SBOX_MANAGED; run ./check.sh engine" >&2; exit 2; }
  dotnet run --project scripts/razorgen/RazorGen.csproj -p:SboxManaged="$SBOX_MANAGED" -- \
    Code build/check/razor
}

GAME_DLL=build/check/bin/Debug/net11.0/package.gamah.terryball.dll

check() { razor; dotnet build Code/Terryball.Check.csproj -v q --nologo -p:SboxManaged="$SBOX_MANAGED"; }

# The editor assembly (Editor/), against the game assembly check builds.
editor() {
  [ -f "$GAME_DLL" ] || check
  dotnet build Editor/Terryball.Editor.Check.csproj -v q --nologo -p:SboxManaged="$SBOX_MANAGED" \
    -p:GameDll="$PWD/$GAME_DLL"
}

# The API whitelist: the engine's own access walker over the sources check compiled. The editor applies
# it at compile time and nothing else does, so this is the only way to see SB500 without it.
whitelist() {
  [ -f "$GAME_DLL" ] || check
  dotnet run --project scripts/whitelist/Whitelist.csproj -p:SboxManaged="$SBOX_MANAGED" -- \
    build/check/obj "$SBOX_MANAGED"
}

test_logic() { dotnet test Tests/Terryball.Tests.csproj -v q --nologo; }

skafinity() { scripts/skafinity/sync.sh "$@"; }

case "${1:-all}" in
  all)        test_logic; check; editor; whitelist ;;
  test)       test_logic ;;
  check)      check ;;
  editor)     editor ;;
  whitelist)  whitelist ;;
  razor)      razor ;;
  engine)     engine ;;
  skafinity)  shift; skafinity "$@" ;;
  *)          echo "usage: $0 [all|test|check|editor|whitelist|razor|engine|skafinity]" >&2; exit 2 ;;
esac
