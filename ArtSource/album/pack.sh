#!/bin/zsh
# pack.sh <out of album.py>     the two downloads: <out>/UNSTRUNG-Soundtrack.zip and <out>/UNSTRUNG-Soundtrack-Lossless.zip, each one folder ready for a music library
set -e; H=${0:A:h}; O=${1:A}; N='UNSTRUNG (Original Soundtrack)'
for k in m4a:UNSTRUNG-Soundtrack lossless:UNSTRUNG-Soundtrack-Lossless; do
  d=$O/pack/${k%%:*}/$N; mkdir -p $d; cp -c $O/${k%%:*}/*.m4a $O/cover.jpg $d/; cp $H/readme.txt "$d/Read me.txt"; (cd $d/..; rm -f $O/${k##*:}.zip; zip -q -r -0 -X $O/${k##*:}.zip $N)
done; ls -la $O/*.zip
