#!/bin/bash
# at.sh tx ty out : put Bead somewhere in the current room and capture
U=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/tools/u.sh
$U eval "var g=Unstrung.Game.I; g.god=true; g.bead.Place($1*32+4,$2*32+8); g.cam.Snap(new UnityEngine.Vector2(g.bead.cx,g.bead.cy),g.room); return 1;" >/dev/null; sleep ${4:-.7}; $U shot Screenshots/$3.png >/dev/null
