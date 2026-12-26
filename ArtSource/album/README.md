The soundtrack, made from the game's own music.

1. `python -I render.py <flac folder> <tune> ...` in the music's Python plays each tune again without compression.
2. `node cover.mjs cover.png` paints the cover.
3. `python album.py <flac folder> cover.png <out>` gives every tune an ending, then writes tagged AAC and Apple Lossless files. Names and order are in `tracks.txt`.
4. `python check.py <out> <flac folder>` checks every file.
5. `./pack.sh <out>` makes the two zips.
