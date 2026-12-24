"""Short-term loudness (1.5 s): where does a tune jump out of itself?"""
import sys, subprocess, numpy as np
from scipy.signal import butter, sosfilt
for f in sys.argv[1:]:
    x=np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',f,'-f','f32le','-ac','1','-ar','22050','-'],capture_output=True).stdout,np.float32); x=x[:len(x)//2+22050*4]; x=sosfilt(butter(2,150,'hp',fs=22050,output='sos'),x)
    n=int(22050*.5); m=10*np.log10(np.convolve((x[:len(x)//n*n].reshape(-1,n)**2).mean(1),np.ones(3)/3,'same')+1e-9); med=np.median(m); top=np.argsort(-m)[:60]; T=[]
    for i in top:
        if m[i]-med>4.5 and all(abs(i-j)>8 for j in T): T.append(i)
    print(f.split('/')[-1][:-4].ljust(16),'range %4.1f'%(np.percentile(m,97)-np.percentile(m,10)),'max +%.1f'%(m.max()-med),' jumps:',' '.join('%.0fs(+%.1f)'%(i*.5,m[i]-med) for i in sorted(T)))
