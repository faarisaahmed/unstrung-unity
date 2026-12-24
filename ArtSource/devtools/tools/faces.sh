#!/bin/bash
# faces.sh: render every townsperson, creature and portrait again and lay them out on work/fA fB npcs
cd "$(dirname "$0")/.."; tools/art.sh devtools/work/st9.png foe/ npc/ | tail -1; tools/foes.sh work/foes.png ""; tools/rigs.sh work/n1.png npc/
python3 - <<'P'
from PIL import Image
i=Image.open('work/foes.png'); w,h=i.size; i.crop((0,0,w,h//2)).save('work/fA.png'); i.crop((0,h//2,w,h)).save('work/fB.png')
i=Image.open('work/n1.png'); o=Image.new('RGB',(1960,1250),(88,92,128)); n=0
for y in range(0,i.height,430):
  for x in range(0,1960,490):
    if n<35: o.paste(i.crop((x+110,y+170,x+390,y+430)).resize((269,250)),((n%7)*280,(n//7)*250)); n+=1
o.save('work/npcs.png')
P
