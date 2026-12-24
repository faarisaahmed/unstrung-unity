import sys
from PIL import Image
o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); a=[Image.open(f).convert('RGB') for f in sys.argv[4:]]; a=[i.resize((w,i.height*w//i.width)) for i in a]; h=max(i.height for i in a); s=Image.new('RGB',(w*c,h*((len(a)+c-1)//c)))
for k,i in enumerate(a): s.paste(i,(k%c*w,k//c*h))
s.save(o)
