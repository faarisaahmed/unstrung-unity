#!/bin/bash
# take_bosses.sh to_project Class:id ...   Copy finished bosses (class, pictures, face, art source) from the main project's workshop into a project's game code.
M=/Users/faaris/WORKSPACE/games/unstrung-unity; D=$1; shift; pre=""
for q in "$@"; do c=${q%%:*}; i=${q##*:}; cp $M/ArtSource/devtools/bosses/$c.cs $D/Assets/Unstrung/Scripts/Bosses/ || exit 1; [ "$M" = "$D" ] || cp $M/ArtSource/art-41-$i.js $D/ArtSource/; rm -f $D/ArtSource/devtools/work/dll/$i.txt; pre="$pre boss/$i face/$i shot/$i"; done
[ "$M" = "$D" ] || python3 $M/ArtSource/devtools/tools/merge_art.py $M $D $pre
