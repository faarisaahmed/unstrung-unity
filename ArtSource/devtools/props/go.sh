#!/bin/zsh
# go.sh name scale prefix...
n=$1; s=$2; shift 2; D=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/work
cd /Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource
node render.mjs --sheet $D/props-$n-sheet.png "$@" | awk '/ERR/||$2+0>3'
node $D/props/asm.mjs $D/props-$n.png $s "$@"
