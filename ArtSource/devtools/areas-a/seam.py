from PIL import Image; import numpy as np
R='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Art/'
rows=[]
for a in 'hollows town gardens catacombs hushwood bastion'.split():
    out=[]
    for n in 'top side under far mid near'.split():
        im=np.asarray(Image.open(R+a+'/'+n+'.png').convert('RGBA')).astype(float); im[...,:3]*=im[...,3:]/255
        s=np.abs(im[:,0]-im[:,-1]).mean(); d=np.abs(im[:,1:]-im[:,:-1]).mean((0,2)); out.append(f'{n} {s:.1f}/{np.percentile(d,95):.1f} {im.shape[1]}x{im.shape[0]}')
        if a in('town','catacombs','bastion','hollows','gardens') and n=='top': rows.append(Image.fromarray(np.concatenate([np.asarray(Image.open(R+a+'/top.png').convert('RGBA'))[80:330,-700:],np.asarray(Image.open(R+a+'/top.png').convert('RGBA'))[80:330,:700]],1)))
    print(a,out)
W=Image.new('RGB',(1400,250*len(rows)),(110,100,140))
for i,r in enumerate(rows): W.paste(r,(0,250*i),r)
W.save('/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/areas-a/seams.png')
