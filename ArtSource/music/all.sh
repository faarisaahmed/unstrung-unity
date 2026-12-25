#!/bin/zsh
# ./all.sh <tune> ...   renders (four at a time, two threads each) and draws old against new.   ./all.sh install   copies everything in out/ogg into the game
cd ${0:a:h}; PY=/Users/faaris/WORKSPACE/games/dragon-flight-ue5/Data/Downloads/MusicTools/venv/bin/python; GAME=../../Assets/Unstrung/Resources/Audio
export OMP_NUM_THREADS=2 OPENBLAS_NUM_THREADS=2 VECLIB_MAXIMUM_THREADS=2
if [ "$1" = install ]; then cp out/ogg/*.ogg $GAME/Music/; for f in out/loops/*; do cat $f; echo; done > $GAME/loops.txt; exit; fi
if [ "$1" = one ]; then nice -n 10 $PY -I orchestrate.py $2 > out/$2.log 2>&1 && nice -n 10 $PY -I cmp.py $2 >> out/$2.log 2>&1; tail -3 out/$2.log | cut -c1-800; exit; fi
mkdir -p out; printf '%s\n' "$@" | xargs -n 1 -P 4 ./all.sh one
