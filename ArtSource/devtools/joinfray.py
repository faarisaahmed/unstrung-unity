import re,sys
p='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Rooms/fray.txt'
s=open(p).read()
if 'room fray_cradle' in s: sys.exit('already joined')
ids=['cradle','loose','fall','nook','gallery','pit','shrine','hall','light','tangle','end']
chunks=re.split(r'\n(?=room )',s)
out=[]
for c in chunks:
    if c.startswith('room look'): continue
    m=re.match(r'room (\S+) ',c)
    if m and m[1] in ids:
        c=re.sub(r'^room (\S+) ',r'room fray_\1 ',c)
        c=re.sub(r'^(door \S) (\S+)$',r'\1 fray_\2',c,flags=re.M)
        c=re.sub(r'^look .*$','look fray',c,flags=re.M)
        head,t=c.split('\ntiles\n'); rows=[r for r in t.split('\n') if r]
        if m[1]=='end':
            # the ledge now carries on: loose planks across the gap, and the way up to Spindletown
            head=head.replace('look fray','look fray\nopen 1\nsky 1')+'\ndoor 9 town_gate:9'
            rows=[r.ljust(60) for r in rows]
            def put(y,x,v): rows[y]=rows[y][:x]+v+rows[y][x+len(v):]
            put(16,41,'====='); put(15,49,'====')
            for y in range(16,20): put(y,55,'#####')
            for y in range(12,16): put(y,59,'9')
        if m[1]=='hall':
            # a chimney in the roof, up to the Lint Chimney and the floorboards beyond
            head+='\ndoor 3 fray_chimney:3'
            def put(y,x,v): rows[y]=rows[y][:x]+v+rows[y][x+len(v):]
            put(0,51,'3333'); put(1,51,'    '); put(2,51,'    ')
            put(8,51,'===='); put(5,53,'===='); put(2,51,'==')
        c=head+'\ntiles\n'+'\n'.join(rows)+'\n'
    out.append(c.rstrip('\n'))
ch=['###############888################']+['#'+' '*32+'#']*6+['#     ######'+' '*21+'#']*2+['#'+' '*32+'#']*3+['#'+' '*22+'k'+' '*9+'#','#'+' '*19+'######'+' '*7+'#','#'+' '*19+'######'+' '*7+'#']+['#'+' '*32+'#']*4+['#       ######'+' '*19+'#']*2+['#'+' '*32+'#']*5+['#   ^^^^^^^           ^^^^^^^    #','############################  ####','############################  ####','############################33####']
out.append('room fray_chimney Lint Chimney\nlook fray\nmusic fray\nzoom 1\ndoor 3 fray_hall:3\ndoor 8 dunes_entry:9\nkey k item {"item":"knot","id":"wanderer"}\ntiles\n'+'\n'.join(ch))
open(p,'w').write('\n'.join(out)+'\n')
