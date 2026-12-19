# Source from tools: default local paths for the game and the Mono compiler. Override with env vars.
common="$HOME/.local/share/Steam/steamapps/common"
export GAME_DIR=${GAME_DIR:-"$common/7 Days To Die"}
export MCS_EXE=${MCS_EXE:-"$common/Proton - Experimental/files/share/wine/mono/wine-mono-11.3.0/lib/mono/4.5/mcs.exe"}
