#!/usr/bin/env bash
# Local alpha package: build/HitchcocksBirds-<version>.zip with one top folder HitchcocksBirds/ (the mod folder),
# reproducible (sorted entries, fixed timestamps and modes), plus SHA-256 of every file and of the ZIP.
# Usage: bash tools/package.sh [--coop] [label]   (default label 0.1.0-alpha.2; needs GAME_DIR/MCS_EXE as tools/build.sh)
# --coop: separate build/HitchcocksBirds-<label>-coop.zip whose HitchcocksBirds.cfg is profiles/all-birds-test.cfg
#         (all 7 modules on), so host and friends install the same ZIP without swapping cfg files.
# No game files are copied; the Config XML is generated from the installed game data at build time.
set -euo pipefail
cd "$(dirname "$0")/.."
. tools/env.sh
coop=0; [[ ${1:-} == --coop ]] && { coop=1; shift; }
label=${1:-0.1.0-alpha.2}
[[ $label =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[a-z0-9.]+)?$ ]] || { echo "bad label $label" >&2; exit 2; }
version=$(sed -n 's/.*<Version value="\([^"]*\)".*/\1/p' ModInfo.xml)
[[ $label == "$version" || $label == "$version"-* ]] || { echo "label $label does not match ModInfo $version" >&2; exit 2; }
pkg=$(bash tools/build.sh)
if (( coop )); then
    install -m644 profiles/all-birds-test.cfg "$pkg/HitchcocksBirds.cfg"
    cmp -s "$pkg/HitchcocksBirds.cfg" "$pkg/profiles/all-birds-test.cfg" || { echo "coop cfg mismatch" >&2; exit 1; }
fi
( cd "$pkg" && find . -type f -printf '%P\n' | LC_ALL=C sort | xargs -d '\n' sha256sum )
zip=build/HitchcocksBirds-$label$( (( coop )) && echo -coop).zip
python3 -B - "$pkg" "$zip" <<'PY'
import os, sys, zipfile
src, out = sys.argv[1], sys.argv[2]
files = sorted(os.path.relpath(os.path.join(d, f), src) for d, _, fs in os.walk(src) for f in fs)
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    for rel in files:
        info = zipfile.ZipInfo("HitchcocksBirds/" + rel.replace(os.sep, "/"), date_time=(2026, 1, 1, 0, 0, 0))
        info.external_attr = 0o644 << 16
        info.compress_type = zipfile.ZIP_DEFLATED
        with open(os.path.join(src, rel), "rb") as f:
            z.writestr(info, f.read(), compresslevel=9)
PY
sha256sum "$zip"
echo "package: $pkg"
