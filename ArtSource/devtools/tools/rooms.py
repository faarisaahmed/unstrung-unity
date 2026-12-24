import random
out=[]
class R:
    def __init__(s,id,name,w,h,mx,my,look='fray',music='fray',zoom=1):
        s.id,s.name,s.w,s.h=id,name,w,h; s.g=[['#']*w for _ in range(h)]; s.head=[f'map {mx} {my}',f'look {look}',f'music {music}',f'zoom {zoom}']; s.keys={}; s.pool=list('abcdefghijklmnopqrstuvwxyzACDEFGHIJKLMNOPQRSTUVWXYZ!$%&*+,;:?<>[]{}~'); s.rng=random.Random(id)
    def fill(s,x0,y0,x1,y1,c):
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): s.g[y][x]=c
        return s
    def air(s,*a): return s.fill(*a,' ')
    def rock(s,*a): return s.fill(*a,'#')
    def roof(s,x0,x1,lo,hi):          # ragged ceiling: open from a wandering height down to row hi
        y=s.rng.randint(lo[0],lo[1]); x=x0
        while x<=x1:
            n=s.rng.randint(3,6); y=max(lo[0],min(lo[1],y+s.rng.choice([-2,-1,1,2])))
            for k in range(x,min(x+n,x1+1)): s.air(k,y,k,hi)
            x+=n
        return s
    def door(s,d,to,x0,y0,x1,y1): s.fill(x0,y0,x1,y1,d); s.head.append(f'door {d} {to}'); return s
    def plat(s,x,y,n): return s.fill(x,y,x+n-1,y,'=')
    def pins(s,x0,x1,y): return s.fill(x0,y,x1,y,'^')
    def at(s,x,y,kind,*args):
        spec=kind+(' '+'|'.join(str(a) for a in args) if args else ''); k=s.keys.get(spec)
        if not k: k=s.keys[spec]=s.pool.pop(0)
        assert s.g[y][x]==' ',(s.id,x,y,kind,s.g[y][x]); s.g[y][x]=k; return s
    def spawn(s,x,y): assert s.g[y][x]==' '; s.g[y][x]='@'; return s
    def thread(s,*p): s.head.append('thread '+' '.join(f'{a},{b}' for a,b in p)); return s
    def done(s):
        out.append('\n'.join([f'room {s.id} {s.name}']+s.head+[f'key {k} {v}' for v,k in s.keys.items()]+['tiles']+[''.join(r) for r in s.g]))

r=R('cradle','The Cradle',42,18,0,0); r.roof(1,40,(2,5),14); r.air(1,8,40,14).rock(15,13,20,14).rock(25,12,29,14).rock(1,13,2,14); r.door('1','loose:1',41,11,41,14)
r.spawn(5,14).at(4,12,'hint',6,'move','{move} to roll').at(12,12,'hint',3,'jump','{jump} to jump. Hold it to jump higher.').at(9,14,'wisp','Threadwisp',"Oh! You're awake, little bead. You rolled off the end of the world, and the world's thread snapped behind you.","See the red line? That's it. What's left of it. Something further in has it wound round its fist.","Follow the red. Bonk what bites. I'd come along, but I'm mostly light.")
r.at(33,14,'lantern').at(27,11,'pot',4); r.thread((3,6),(12,8),(22,8),(32,7),(42,11)); r.done()

r=R('loose','Loose Ends',78,23,48,0); r.roof(1,76,(3,6),15); r.air(1,9,76,15).door('1','cradle:1',0,12,0,15).door('2','fall:1',77,12,77,15)
r.at(7,12,'hint',4,'hit','{hit} to Bonk. Every third hit in a row lands harder.').at(15,15,'foe','lintmite').at(19,15,'pot',5)
r.rock(23,13,30,15); r.fill(31,13,31,13,'\\'); r.rock(31,14,31,15); r.fill(32,14,32,14,'\\').rock(32,15,32,15).fill(33,15,33,15,'\\'); r.at(26,12,'foe','lintmite').at(29,10,'hint',3,'tuck','Hold {down} while rolling to tuck. Slopes and ramps will fling you.')
r.fill(41,15,41,15,'/').rock(42,15,44,15).fill(42,14,42,14,'/').rock(43,14,44,14); r.air(45,14,50,20).pins(45,50,20); r.at(37,15,'pot',4)
r.at(56,15,'foe','knotling').at(61,8,'foe','threadfly').rock(64,13,69,15).plat(58,12,4).at(67,12,'pot',8).at(72,15,'lantern'); r.at(52,15,'lore','A dropped label','"Hand-wound at the Haberdashery. Do not unravel." Someone has unravelled it.')
r.thread((0,11),(12,7),(27,8),(40,9),(54,7),(68,8),(78,11)); r.done()

r=R('fall','Threadfall',34,47,134,0,'fray'); r.air(1,4,32,43); r.rock(1,9,9,12).rock(1,13,4,30).rock(28,4,32,16).rock(26,24,32,27).rock(30,28,32,34)
r.door('1','loose:2',0,5,0,8).door('2','nook:1',33,40,33,43); r.plat(13,12,5).plat(20,15,5).plat(13,19,5).plat(21,22,4).rock(5,23,10,26).plat(14,26,5).plat(21,30,5).plat(13,33,5).plat(6,36,5).plat(14,39,6)
r.rock(1,27,4,34).air(1,24,4,26).fill(5,24,5,26,'B').air(6,24,10,26).rock(5,27,10,28).rock(5,23,10,23); r.at(2,26,'beadling'); r.at(8,8,'lantern').at(16,18,'foe','lintmite').at(24,10,'foe','threadfly').at(12,30,'foe','threadfly').at(28,23,'foe','knotling').at(22,43,'foe','lintmite').at(28,43,'lantern').at(8,26,'pot',5).at(16,38,'pot',5)
r.pins(1,9,43); r.thread((0,4),(10,7),(18,16),(12,24),(20,32),(26,38),(34,40)); r.done()

r=R('nook','Spindle Nook',46,25,176,34,'nook'); r.air(1,3,44,20); r.rock(6,10,15,12).rock(26,10,44,12); r.air(9,0,11,3); r.fill(9,0,11,0,'3'); r.head.append('door 3 shrine:2')
r.door('1','fall:2',0,17,0,20).door('2','gallery:1',45,17,45,20).door('4','hall:1',45,6,45,9); r.plat(1,17,4).plat(1,13,4)
r.at(23,20,'spindle').at(33,20,'mender').at(12,20,'lore','Stitched on the wall','THE RED THREAD CROSSES HERE. The gap is wider than a bead can jump. Beads used to know a trick for that.').at(39,20,'lantern').at(17,20,'lantern').at(32,9,'lantern').at(28,18,'hint',4,'map','{map} shows where you have been.').at(20,15,'hint',6,'buff','When you are chipped: hold {focus} while rolling to spend Spin and Buff a Coat back.')
r.g[20][24]='@'; r.at(12,6,'hint',3,'dash','{dash} to dash. Jump, then dash, to cross the gap.')
r.thread((0,15),(8,8),(20,5),(32,7),(46,6)); r.done()

r=R('gallery','Tangle Gallery',54,20,228,58); r.roof(1,52,(2,4),15); r.air(1,7,52,15).door('1','nook:2',0,12,0,15).door('2','pit:1',53,12,53,15)
r.at(1,12,'gate',4).at(52,12,'gate',4).plat(12,12,6).plat(36,12,6).plat(23,9,8).at(4,15,'lantern').at(49,15,'lantern'); r.at(26,15,'ambush','gallery','lintmite,18,15;lintmite,36,15;threadfly,27,5','stitchgrub,42,15;knotling,14,15','pincushion,44,15;threadfly,16,6;knotling,24,15'); r.at(9,15,'pot',5).at(45,15,'pot',6); r.done()

r=R('pit','Needle Pit',66,27,288,58,'deep'); r.roof(1,64,(1,3),24); r.air(1,5,64,24).rock(0,12,10,26).rock(24,12,33,26).rock(50,12,65,26).pins(11,23,24).pins(34,49,24)
for a,b in ((13,15),(18,20)): r.rock(a,15,b,24).pins(a,b,14)
for a,b in ((36,38),(41,43),(46,47)): r.rock(a,14,b,24).pins(a,b,13)
r.door('1','gallery:2',0,8,0,11).door('2','shrine:1',65,8,65,11); r.at(6,9,'hint',3,'pogo','In the air, hold {down} and press {hit} to bounce on pins.').at(4,11,'lantern').at(28,11,'lantern').plat(25,8,3).rock(29,4,33,5).at(31,3,'beadling').at(56,11,'foe','pincushion').at(41,7,'foe','threadfly').at(60,11,'pot',8).at(31,11,'pot',4); r.done()

r=R('shrine','Pebble Shrine',42,20,176,2,'deep'); r.air(1,4,40,15).door('1','pit:2',0,12,0,15); r.rock(12,15,20,15).rock(14,14,18,14).at(16,13,'dash').at(7,15,'lantern').at(22,15,'lore','River pebble','It never stopped rolling, even after the river did. Take it. Go sideways, very fast.')
r.air(25,16,33,18).pins(25,33,18); r.air(37,16,39,18); r.fill(37,19,39,19,'2'); r.head.append('door 2 nook:3'); r.at(35,15,'lantern'); r.done()

r=R('hall','Moth-Eaten Hall',88,24,228,24); r.roof(1,86,(2,5),13); r.air(1,6,86,13).door('1','nook:4',0,10,0,13).door('2','light:1',87,10,87,13)
r.air(13,14,22,20).pins(13,22,20).air(39,14,48,20).pins(39,48,20).air(72,14,81,20).pins(72,81,20)
r.at(5,13,'lantern').at(30,13,'foe','stitchgrub').at(35,13,'pot',5).at(43,6,'foe','threadfly').rock(56,11,60,13).at(58,10,'foe','pincushion').at(52,13,'foe','knotling').at(65,13,'foe','stitchgrub').at(69,13,'pot',8).at(26,6,'foe','fuzzdrop') .at(85,13,'lantern')
r.thread((0,8),(18,9),(34,7),(50,8),(66,6),(88,9)); r.done()

r=R('light','Last Light',34,16,322,24,'nook'); r.air(1,3,32,11).door('1','hall:2',0,8,0,11).door('2','tangle:1',33,8,33,11); r.at(15,11,'spindle').at(24,11,'lore','Scratched in chalk','IT WAS JUST KNITTING ONCE. Someone left the needles in. When it stabs low, jump. When its fist comes down, move, then make it sorry.').at(6,11,'lantern').at(29,11,'lantern'); r.g[11][16]='@'; r.thread((0,7),(16,5),(34,8)); r.done()

r=R('tangle','The Tangle',46,18,362,24,'tangle',zoom=1.08); r.air(1,2,44,14).door('1','light:2',0,11,0,14).door('2','end:1',45,11,45,14).at(1,11,'gate',4).at(44,11,'gate',4).at(31,14,'gnarlknot'); r.thread((0,8),(12,5),(24,8),(31,9)); r.done()

r=R('end','The Snapped End',60,20,414,24,'sky',zoom=1.0); r.air(0,0,59,19); r.rock(0,16,34,19).rock(0,0,0,11).rock(35,18,36,19); r.door('1','tangle:2',0,12,0,15); r.spawn(21,15); r.at(25,15,'finale').at(9,15,'lantern').at(16,15,'lore','The end of the thread','It was cut. Cleanly. With scissors.'); r.thread((0,10),(10,11),(20,12),(30,14)); r.done()
open('/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Rooms/fray.txt','w').write('\n'.join(out)+'\n')
# ---- the single look-approval screen
out.clear()
r=R('look','Loose Ends',58,18,0,0); r.air(1,0,56,14); r.rock(1,15,56,17).rock(30,12,40,14).rock(41,13,42,14).rock(43,15,43,15).rock(0,0,0,17)
r.fill(41,12,41,12,'\\').fill(42,13,42,13,'\\').fill(43,14,43,14,'\\').rock(42,14,42,14)
r.rock(20,0,33,2).rock(24,3,30,4).rock(50,9,57,14).rock(1,0,6,1)
r.at(9,14,'piece','fray/spool',.92,0,-40).at(16,14,'piece','fray/needle',.62,17,-41,0,-1.2).at(18,14,'piece','fray/needle',-.5,-9,-42,0,-1.5).at(46,14,'piece','fray/needle',.7,-14,-41,0,-1.4)
r.at(26,5,'piece','fray/hang1',.75,0,-39,0,1.1).at(22,3,'piece','fray/hang2',.7,0,-39,0,1.1).at(31,3,'piece','fray/hang2',-.55,0,-39,.3,1.1)
r.at(37,14-3,'piece','fray/button',.55,-18,-7,0,.28) if False else None
r.at(28,14,'lantern',4) if False else r.at(26,14,'lantern',4); r.at(21,14,'foe','lintmite').at(36,11,'foe','lintmite').at(47,14,'foe','lintmite').at(17,7,'piece','fx/shaft',2.4,16,-85).at(43,7,'piece','fx/shaft',2.6,18,-85).at(12,14,'pot',5).at(33,11,'pot',6).at(45,14,'pot',6)
r.at(4,14,'piece','fg/tangle1',.62,0,60,-2,-3.4).at(38,11,'piece','fg/tangle2',.8,0,60,0,-5.4); r.spawn(14,14)
r.thread((0,8),(8,6),(17,7),(29,8),(44,6),(58,7)); r.done()
s=open('/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Rooms/fray.txt').read()
s=s[:s.index('room look ')] if 'room look ' in s else s
open('/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Rooms/fray.txt','w').write(s.rstrip('\n')+'\n'+out[0]+'\n')
