import sys, subprocess, numpy as np
from scipy.signal import welch
B=[31,63,125,250,500,1000,2000,4000,8000,14000]
for f in sys.argv[1:]:
    x=np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',f,'-f','f32le','-ac','2','-ar','44100','-'],capture_output=True).stdout,np.float32).reshape(-1,2)
    m=x.mean(1); fr,p=welch(m,44100,nperseg=8192); r=[10*np.log10(p[(fr>b/1.41)&(fr<b*1.41)].sum()+1e-15) for b in B]; t=10*np.log10(p.sum())
    s=x[:,0]-x[:,1]; print(f.split('/')[-1][:28].ljust(28),' '.join('%5.0f'%(v-t) for v in r),' side %.0f'%(10*np.log10((s**2).mean()/((x.sum(1))**2).mean()+1e-9)))
