"""rig.py out.png [--px 120] [--pose tele|strike] id[:WxH] ...   whole puppets assembled from Resources/Art, big and at game size (78 px/unit).
WxH draws the collision box in game pixels (32 = 1 unit), foot-centred."""
import sys, json, math
from PIL import Image, ImageDraw
A='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Art/'
art={l.split()[0]:tuple(map(float,l.split()[1:4])) for l in open(A+'art.txt') if len(l.split())==4}
rigs={l.split(' ',1)[0]:json.loads(l.split(' ',1)[1]) for l in open(A+'rigs.txt') if ' ' in l}
av=sys.argv[1:]; out=av.pop(0); px=120; pose=''
if '--px' in av: i=av.index('--px'); px=int(av[i+1]); del av[i:i+2]
if '--pose' in av: i=av.index('--pose'); pose=av[i+1]; del av[i:i+2]
def draw(id,s):
    ps=rigs[id]; items=[]
    for p in ps:
        if p['art'] not in art: print('MISSING ART',p['art']); continue
        ppu,ax,ay=art[p['art']]; im=Image.open(A+p['art']+'.png').convert('RGBA'); k=p.get('k',1)*s/ppu; r=p.get('r',0); m=p.get('m','none'); a=p.get('a',0)
        if pose=='tele': r+= -a if m=='arm' else a*.8 if m=='jaw' else 0
        if pose=='strike': r+= a if m in('arm','jaw') else 0
        im=im.resize((max(1,round(im.width*k)),max(1,round(im.height*k))),Image.LANCZOS); X=ax*im.width; Y=(1-ay)*im.height
        if p.get('f'): im=im.transpose(Image.FLIP_LEFT_RIGHT); X=im.width-X
        q=int(math.hypot(im.width,im.height))+4; c=Image.new('RGBA',(q*2,q*2)); c.paste(im,(round(q-X),round(q-Y))); c=c.rotate(r,Image.BICUBIC); items.append((c,p['x']*s-q,-p['y']*s-q))
    bb=[1e9,1e9,-1e9,-1e9]
    for c,x,y in items:
        b=c.getbbox()
        if b and 1: bb=[min(bb[0],x+b[0]),min(bb[1],y+b[1]),max(bb[2],x+b[2]),max(bb[3],y+b[3])]
    return items,bb
tiles=[]
for a in av:
    id,_,box=a.partition(':'); row=[]
    for s in (px,78):
        it,bb=draw(id,s); w=int(bb[2]-bb[0])+40; h=int(max(bb[3],10)-bb[1])+50; im=Image.new('RGBA',(w,h),(106,99,144,255)); ox,oy=20-bb[0],20-bb[1]
        for c,x,y in it: im.alpha_composite(c,(max(0,round(ox+x)),max(0,round(oy+y))),(max(0,-round(ox+x)),max(0,-round(oy+y))))
        d=ImageDraw.Draw(im); d.line([(0,oy),(w,oy)],fill=(255,255,255,120))
        if box: bw,bh=map(int,box.split('x')); d.rectangle([ox-bw/64*s,oy-bh/32*s,ox+bw/64*s,oy],outline=(120,255,160,255))
        d.text((6,h-14),id,fill='white'); row.append(im)
    W=sum(i.width for i in row); H=max(i.height for i in row); t=Image.new('RGBA',(W,H),(60,56,90,255)); x=0
    for i in row: t.paste(i,(x,H-i.height)); x+=i.width
    tiles.append(t)
rows=[]; cur=[]; w=0
for t in tiles:
    if cur and w+t.width>2200: rows.append(cur); cur=[]; w=0
    cur.append(t); w+=t.width
rows.append(cur); im=Image.new('RGB',(max(sum(t.width for t in r) for r in rows),sum(max(t.height for t in r) for r in rows)),(40,36,60)); y=0
for r in rows:
    x=0
    for t in r: im.paste(t,(x,y)); x+=t.width
    y+=max(t.height for t in r)
im.save(out); print(im.size)
