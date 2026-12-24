#!/bin/bash
# ui.sh out.png wait '<C# with G = Game.I>'  : run code in the live game with real frames, wait, photograph the whole screen, HUD included.
T=$(dirname "$0"); o=$1; case $o in /*) ;; *) o=$(cd $T/../work; pwd)/$o;; esac; $T/u.sh eval "var G=Unstrung.Game.I; Unstrung.Game.Hold=false; Unstrung.GameInput.Driven=true; $3; return 1;" | grep -v '^1$' | head -c 700; sleep $2; $T/u.sh shot "$o" | grep -i error
