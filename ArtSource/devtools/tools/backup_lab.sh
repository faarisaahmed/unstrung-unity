#!/bin/bash
# keep a copy of the lab's own changes beside the real project (outside Assets, so Unity ignores it)
B=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/incoming; mkdir -p $B
cd /Users/faaris/.claude/jobs/1edd56c6/tmp/lab && rsync -a --delete --exclude '*.meta' Assets/Unstrung/Scripts Assets/Unstrung/Editor $B/
rsync -a --delete --include '*/' --include '*.uss' --include '*.uxml' --include '*.txt' --include '*.json' --include '*.shader' --exclude '*' Assets/Unstrung/Resources $B/
mkdir -p $B/ArtSource; rsync -a ArtSource/*.js ArtSource/*.mjs ArtSource/*.md $B/ArtSource/; rsync -a ArtSource/devtools/tools $B/
du -sh $B
