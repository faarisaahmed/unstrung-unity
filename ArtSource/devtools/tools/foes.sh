#!/bin/bash
# foes.sh out.png prefix... : contact sheet of whole foes at twice game size
T=$(dirname "$0"); o=$1; shift; python3 - "$T" "$o" "$@" <<'P'
import sys,json,math
T,o,*pre=sys.argv[1:]; sys.path.insert(0,T); A='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Art/'
src=open(T+'/rig.py').read(); i=src.index("tiles=[]"); sys.argv=['x','o']; exec(src[:i])
ids=[r for r in rigs if any(r.startswith('foe/'+p) for p in pre)]; C=8; S=130; H=230; W=250
im=Image.new('RGBA',(C*W,H*((len(ids)+C-1)//C)),(88,92,128,255)); d=ImageDraw.Draw(im)
for n,id in enumerate(ids):
    try: it,bb=draw(id,S)
    except Exception as e: print(id,e); continue
    w,h=bb[2]-bb[0],bb[3]-bb[1]; k=min(1,(W-10)/w,(H-24)/h); t=Image.new('RGBA',(int(w)+4,int(h)+4))
    for c,x,y in it: t.alpha_composite(c.crop((0,0,c.width,c.height)) if x-bb[0]>=0 and y-bb[1]>=0 else c.crop((max(0,int(bb[0]-x)),max(0,int(bb[1]-y)),c.width,c.height)),(max(0,int(x-bb[0])),max(0,int(y-bb[1]))))
    t=t.resize((max(1,int(t.width*k)),max(1,int(t.height*k))),Image.LANCZOS); X=n%C*W+(W-t.width)//2; Y=n//C*H+H-20-t.height; im.alpha_composite(t,(X,Y)); d.text((n%C*W+4,n//C*H+H-14),id[4:],fill='white')
im.convert('RGB').save(o)
P
