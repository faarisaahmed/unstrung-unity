#!/usr/bin/env python3
"""merge_art.py from_project to_project prefix...   Copy finished pictures and their lines in art.txt and rigs.txt (boss/hush face/hush ...)."""
import sys,os,glob,shutil
src,dst,*pre=sys.argv[1:]; A='Assets/Unstrung/Resources/Art/'
n=0
for p in pre:
    for f in glob.glob(f'{src}/{A}{p}*.png'):
        r=f[len(src)+1:]; t=f'{dst}/{r}'; os.makedirs(os.path.dirname(t),exist_ok=True)
        if not os.path.exists(t) or open(t,'rb').read()!=open(f,'rb').read(): shutil.copyfile(f,t); n+=1
for name in ('art.txt','rigs.txt'):
    def load(q): return {l.split(' ',1)[0]:l for l in open(f'{q}/{A}{name}').read().split('\n') if l.strip()}
    a,b=load(src),load(dst); k=0
    for key,l in a.items():
        if any(key.startswith(p) for p in pre) and b.get(key)!=l: b[key]=l; k+=1
    open(f'{dst}/{A}{name}','w').write('\n'.join(b.values())+'\n'); print(name,k,'lines')
print(n,'pictures')
