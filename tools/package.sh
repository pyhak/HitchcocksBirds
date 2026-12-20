#!/usr/bin/env bash
# E9.3: build the mod package and print its file list with SHA-256 checksums (reproducibility check).
# Usage: bash tools/package.sh   (needs GAME_DIR/MCS_EXE as for tools/build.sh; no game files are copied)
set -euo pipefail
cd "$(dirname "$0")/.."
. tools/env.sh
pkg=$(bash tools/build.sh)
( cd "$pkg" && find . -type f -printf '%P\n' | LC_ALL=C sort | xargs -d '\n' sha256sum )
echo "package: $pkg"
