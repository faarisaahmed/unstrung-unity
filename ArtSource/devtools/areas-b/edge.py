import sys
from PIL import Image
A='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Art/'
for a in 'cistern kilns mirror bellfry archive warrens'.split():
    for n in 'far mid near moon prop1 prop2 prop3 prop4 hang1 hang2 lamp tuft1 tuft2 tuft3 corner'.split():
        al=Image.open(A+f'{a}/{n}.png').convert('RGBA').getchannel('A'); w,h=al.size; o=[]
        def run(box): 
            d=list(al.crop(box).getdata()); return sum(v>60 for v in d)
        for k,b in dict(top=(0,0,w,1),left=(0,0,1,h),right=(w-1,0,w,h),bottom=(0,h-1,w,h)).items():
            if n in('far','mid','near') and k!='top': continue
            if n.startswith('hang') and k=='top' or n=='lamp' and k=='top': continue
            c=run(b)
            if c>2:o.append(f'{k}:{c}')
        if o: print(a,n,al.size,*o)
