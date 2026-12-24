#!/bin/zsh
# go.sh area [id-prefix]: render and assemble
cd /Users/faaris/WORKSPACE/games/unstrung-unity; S=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/work; p=${2:-$1_}
node ArtSource/render.mjs foe/$p | grep -v 's$' ; node $S/foes-b/asm.mjs $S/foes-b-$1${3}.png $p
