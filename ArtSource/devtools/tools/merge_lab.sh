#!/bin/bash
# merge_lab.sh  : bring the lab copy's engine, data, tools and own pictures into the real project. A copy of what was there is kept in ArtSource/devtools/before-merge.
set -e; M=/Users/faaris/WORKSPACE/games/unstrung-unity; J=${1:-/Users/faaris/.claude/jobs/1edd56c6/tmp/lab}; U=Assets/Unstrung; B=$M/ArtSource/devtools/before-merge
mkdir -p $B; for d in Scripts Editor Resources/UI Resources/Data Resources/Rooms Resources/Shaders; do mkdir -p $B/$d; rsync -a --exclude '*.meta' $M/$U/$d/ $B/$d/; done; cp $M/$U/Resources/Art/{art,rigs}.txt $B/
for d in Scripts Editor Resources/UI Resources/Data Resources/Rooms Resources/Shaders; do rsync -a --exclude '*.meta' $J/$U/$d/ $M/$U/$d/; done
cp $J/ArtSource/{art-21-story,art-3-fx,art-4-hud,art-40-gnarlknot}.js $M/ArtSource/
for t in duel.sh roam.sh ui.sh sheet2.py; do sed "s#$J#$M#g" $J/ArtSource/devtools/tools/$t > $M/ArtSource/devtools/tools/$t; done; chmod +x $M/ArtSource/devtools/tools/*.sh   # the other tools carry each project's own path
python3 $M/ArtSource/devtools/tools/merge_art.py $J $M ui/ fx/ face/gnarlknot item/
rm -f $M/ArtSource/devtools/work/dll/*.txt
