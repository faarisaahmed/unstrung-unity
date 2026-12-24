#!/bin/bash
# look.sh out.png cols "room room:tx,ty ..."  : rooms side by side, from the running game
O=$1; case $O in /*) ;; *) O=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/work/$O;; esac
"$(dirname "$0")/u.sh" eval "return Trial.Look(\"$3\",\"$O\",$2);" | cut -c1-1500; sips -Z ${4:-2000} "$O" >/dev/null
