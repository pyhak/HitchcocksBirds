# Source in bash. GUI automation for the isolated graphical trial client (X11/XWayland + ydotool).
# Needs: xdotool, ImageMagick import, ydotool with a running ydotoold (see tools/gui/README.md).
# Coordinates for move/c are in a 960x540 screenshot space. Use only with an isolated trial profile.
export YDOTOOL_SOCKET=${YDOTOOL_SOCKET:-${XDG_RUNTIME_DIR:-/tmp}/hb-ydo.sock}
HB_OUT=${HB_OUT:-${TMPDIR:-/tmp}/hb-gui}; mkdir -p "$HB_OUT"
hb_log(){ ls -td "${TEST_PARENT:-$HOME/dev}"/hb-e1a.????????/run.* 2>/dev/null | head -1 | sed 's#$#/client.log#'; }
hb_window(){
    w=$(xdotool search --onlyvisible --class '7DaysToDie.x86_64' 2>/dev/null | head -1)
    [[ $w ]] || { echo "no game window" >&2; return 1; }
    eval "$(xdotool getwindowgeometry --shell "$w" 2>/dev/null)"
    timeout 3 xdotool windowactivate --sync "$w" 2>/dev/null || true
}
active(){ [[ $(xdotool getactivewindow 2>/dev/null) == "$w" ]] || { echo "focus lost" >&2; return 1; }; }
move(){ local tx=$((X + $1 * WIDTH / 960)) ty=$((Y + $2 * HEIGHT / 540)) x y win dx dy i
    for i in {1..25}; do active || return 1
        read -r x y win <<<"$(xdotool getmouselocation 2>/dev/null | sed -E 's/x:([0-9]+) y:([0-9]+) screen:0 window:([0-9]+)/\1 \2 \3/')"
        dx=$((tx - x)); dy=$((ty - y))
        if ((dx * dx + dy * dy < 16)) && [[ $win == "$w" ]]; then return 0; fi
        ydotool mousemove -- $((dx / 2)) $((dy / 2)) >/dev/null; sleep .06
    done; echo "move failed" >&2; return 1; }
c(){ move "$@" && { active && ydotool click 0xc0 >/dev/null; sleep .4; }; }
k(){ active && ydotool key "$1:1" "$1:0" >/dev/null; sleep .3; }
t(){ active && ydotool type "$1" >/dev/null; }
shot(){ import -window "$w" -resize 960x "$HB_OUT/${1:-shot}.png" 2>/dev/null; echo "$HB_OUT/${1:-shot}.png"; }
# Console (F1 = key 59). Estonian layout: '-' is key 53, '_' is Shift+53. tp needs integer coordinates.
con(){ k 59; sleep .6; local s; for s in "$@"; do hb_type "$s"; k 28; sleep .5; done; k 59; sleep .5; }
hb_type(){ local s=$1 part; while [[ $s == *[-_]* ]]; do part=${s%%[-_]*}; [[ $part ]] && t "$part"
        if [[ ${s:${#part}:1} == - ]]; then k 53; else ydotool key 42:1 53:1 53:0 42:0 >/dev/null; fi
        s=${s:${#part}+1}; done; [[ $s ]] && t "$s"; true; }
tp(){ con "tp $1 $2 $3 n"; sleep "${4:-3}"; }
