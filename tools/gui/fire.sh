#!/usr/bin/env bash
# fire.sh ID : closed-loop aim at a watched bird and shoot once (needs a gun in the active slot).
cd -P "$(dirname "$0")/../.."; . tools/gui/lib.sh; hb_window || exit 1; L=$(hb_log)
for i in 1 2 3 4 5 6 7 8; do
    read -r mx my dist dyaw dpitch < <(python3 tools/gui/aim.py "$L" "$1" 2>/dev/null) || { echo "no bird $1"; exit 1; }
    if python3 -c "import math,sys; d,y,p=map(float,sys.argv[1:]); t=math.degrees(math.atan2(${TOL:-.25},d)); sys.exit(not(abs(y)<t and abs(p)<t))" "$dist" "$dyaw" "$dpitch"; then
        ydotool click 0xc0 >/dev/null; sleep 1.2; grep -E "Vulture $1 killed" "$L" | tail -1 | cut -c33-120; exit 0; fi
    active && ydotool mousemove -- "$mx" "$my" >/dev/null; sleep 1.15
done
