#!/usr/bin/env bash
# Replace the vendored skafinity with skafinity's latest master. The copy is verbatim: a change to it
# belongs upstream. Takes ../skafinity's origin/master when that checkout exists, else clones GitHub.
# Usage: sync.sh [--check]   --check only says whether the copy is behind.
set -euo pipefail
cd "$(dirname "$0")/../.."
URL=https://github.com/Gamah/skafinity.git
SIBLING=../skafinity
PIN=scripts/skafinity/UPSTREAM

src=$(mktemp -d); trap 'rm -rf "$src"' EXIT
if git -C "$SIBLING" rev-parse --git-dir >/dev/null 2>&1; then
  git -C "$SIBLING" fetch -q origin master
  sha=$(git -C "$SIBLING" rev-parse origin/master)
  git -C "$SIBLING" archive "$sha" sbox/Code/Skafinity sbox/Assets/skafinity.config.json | tar -x -C "$src"
else
  git clone -q --depth 1 "$URL" "$src/repo"
  sha=$(git -C "$src/repo" rev-parse HEAD)
  mv "$src/repo/sbox" "$src/sbox"
fi

if [ "${1:-}" = --check ]; then
  [ "$(cat "$PIN" 2>/dev/null)" = "$sha" ] && { echo "skafinity is current (${sha:0:7})"; exit 0; }
  echo "skafinity is behind: $(cat "$PIN" 2>/dev/null | cut -c1-7) vendored, ${sha:0:7} upstream" >&2; exit 1
fi

rm -rf Code/Skafinity
cp -r "$src/sbox/Code/Skafinity" Code/Skafinity
cp "$src/sbox/Assets/skafinity.config.json" Assets/
echo "$sha" > "$PIN"
echo "vendored skafinity ${sha:0:7}"
