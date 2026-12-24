"""pages.py out.png n [n ...] : the story pages with their sheets laid together."""
import sys; from PIL import Image
A='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Art/ui/'; import os
ns=sys.argv[2:]; c=2 if len(ns)>1 else 1; w,h=(950,534) if c==2 else (1800,1012); o=Image.new('RGB',(w*c,h*((len(ns)+c-1)//c)))
for i,n in enumerate(ns):
    im=Image.open(f'{A}story{n}.png').convert('RGBA')
    for l in ('mid','near'):
        p=f'{A}story{n}.{l}.png'
        if os.path.exists(p): im=Image.alpha_composite(im,Image.open(p).convert('RGBA'))
    o.paste(im.convert('RGB').resize((w-6,h-6),Image.LANCZOS),(i%c*w+3,i//c*h+3))
o.save(sys.argv[1])
