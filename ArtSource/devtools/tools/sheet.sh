#!/bin/bash
# sheet.sh out f1 f2 ... : 2-column contact sheet
cd /Users/faaris/WORKSPACE/games/unstrung-unity/Screenshots; python3 - "$@" <<'P'
import sys; from PIL import Image
o,*fs=sys.argv[1:]; W,H=960,540; im=Image.new('RGB',(W*2,H*((len(fs)+1)//2)))
for i,f in enumerate(fs): im.paste(Image.open(f+'.png').convert('RGB').resize((W,H),Image.LANCZOS),((i%2)*W,(i//2)*H))
im.save(o+'.png')
P
