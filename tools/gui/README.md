# GUI automation for isolated trial runs

Used by agents for runtime gates in the graphical trial client (`tools/trial.sh`). Only with the isolated trial profile, never a real save, and only when the user permits local input automation. The user should not touch mouse/keyboard during a run.

```bash
export YDOTOOL_SOCKET=${XDG_RUNTIME_DIR:-/tmp}/hb-ydo.sock
ydotoold -p "$YDOTOOL_SOCKET" &            # stop afterwards by its PID
L=$(bash tools/gui/newgame.sh --quest --flock)   # fresh profile, Pregen06k01 Offline, spawned
. tools/gui/lib.sh; hb_window
con "dm" "buff god" "giveself gunHandgunPistolAdmin 6 1 true false" "giveself ammo9mmBulletBall 1 300 true false"
tp 247 39 -900                             # integer coordinates only
bash tools/gui/fire.sh 200                 # aim and shoot bird id 200 (needs [HB.E1d.6] aim line)
shot name                                  # screenshot to $HB_OUT/name.png (outside the repo)
pkill -f '^\./7DaysToDie.x86_64'            # stop the client started by trial.sh (in menus SIGTERM can be ignored: kill -9 that PID)
```

- Menu points (960x540): Esc menu Exit (75,80); Play (88,270); Continue tab (591,19); Start (583,511); Spawn (480,222); news continue (478,451).
- Rally activation in house_burnt_01: `tp 246 39 -857`, mouse moves `140 215`, `0 250`, `130 0`, `-95 -90`, `277 187`, then `k 18` (E).
- God buff and items are lost after death; re-apply after load. Newly given items may land in the backpack: open inventory (`k 15`) and shift-click (447,304).
- Keep screenshots and logs outside the repo (`HB_OUT`).
