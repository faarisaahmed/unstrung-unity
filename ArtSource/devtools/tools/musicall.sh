#!/bin/bash
# renders every track not yet in the project, 3 at a time
S=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/work; M=/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Audio/Music
grep -ohE "^  [a-z_]+: ?\{|^export const [a-z_]+|^const [a-z_]+ = \{" /Users/faaris/WORKSPACE/games/metroidvania/src/audio/tracks/set*.js > /dev/null
one() { id=$1; [ -f $M/$id.ogg ] && exit 0; node /Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/tools/render.mjs music $id > $S/audio/$id.log 2>&1 && python3 /Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/tools/mix.py $id >> $S/audio/$id.log 2>&1; rm -f $S/audio/$id.*.f32 $S/audio/$id.wav; tail -1 $S/audio/$id.log; }
export -f one; export S M
printf '%s\n' hollows town gardens catacombs hushwood bastion cistern kilns mirror bellfry archive warrens frost loom cradle unwoven dunes echoes boss boss_mid boss_keeper boss_optional victory boss_selene boss_hollow boss_unraveller boss_weaver boss_firstbead ending_a ending_b credits | xargs -P 3 -I{} bash -c 'one {}'
