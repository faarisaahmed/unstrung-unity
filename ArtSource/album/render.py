"""python -I render.py <folder> <tune> ...    plays tunes exactly as for the game, but keeps them lossless (24 bit .flac). Runs in the music's own Python, see ../music/all.sh"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'music')); import orchestrate as O
real = O.sf.SoundFile
class Keep(real):
    def __init__(s, f, mode='r', *a, **k):
        if mode == 'w' and str(f).endswith('.ogg'): super().__init__(str(f)[:-4] + '.flac', 'w', a[0], a[1], format='FLAC', subtype='PCM_24')
        else: super().__init__(f, mode, *a, **k)
O.sf.SoundFile = Keep
for t in sys.argv[2:]: O.produce(t, sys.argv[1])
