#!/bin/zsh
# go.sh area [prefix...] : check, render, mock
S=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/work; cd /Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource; a=$1; shift
node --check art-10-$a.js && node --check art-11-terrain.js && node render.mjs --sheet $S/areas-c-$a.png ${@:-$a/} | grep -v " [0-9.]*s$"; node $S/areas-c/mock.mjs $a $S/areas-c/mock-$a.png
