#!/bin/bash
# room.sh id tx ty out  -- warp, place Bead, settle, capture
U=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/tools/u.sh
$U eval "var g=Unstrung.Game.I; g.god=true; if(g.room.id!=\"$1\"||g.mode!=Unstrung.Game.Mode.Play) g.Warp(\"$1\"); g.bead.Place($2*32+4,$3*32+8); g.cam.Snap(new UnityEngine.Vector2(g.bead.cx,g.bead.cy),g.room); return 1;" >/dev/null
sleep ${5:-1}; $U shot Screenshots/$4.png >/dev/null
