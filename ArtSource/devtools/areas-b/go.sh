#!/bin/zsh
# go.sh area [prefixes...]
S=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/work; cd /Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource; a=$1; shift
P=($a/); [[ $# -gt 0 ]] && P=(${@/#/$a/})
node render.mjs --sheet $S/areas-b/s-$a.png $P | grep -E 'ERR|Error' ; node $S/areas-b/mock.mjs $a $S/areas-b/m-$a.png ${PA:-1} ${PB:-2}
