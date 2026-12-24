#!/bin/zsh
cd ${0:a:h}; PY=/Users/faaris/WORKSPACE/games/dragon-flight-ue5/Data/Downloads/MusicTools/venv/bin/python
printf '%s\n' "$@" | OMP_NUM_THREADS=2 OPENBLAS_NUM_THREADS=2 xargs -P 4 -I{} sh -c "$PY -I orchestrate.py {} > out/{}.log 2>&1; tail -1 out/{}.log | cut -c1-400"
