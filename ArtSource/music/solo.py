"""How much breath and hiss does each soloist carry? Energy between the harmonics (2-9 kHz) against the whole note."""
import sys, os, numpy as np; HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE)
import orchestrate as O
for nm in sys.argv[1:]:
    i,a=nm.split(':'); r=O.I.get(i).range; mid=max(r[0],min(r[1]-7,74 if i not in('vc_solo','bcl','tbn','hn') else 57)); c=O.Cue('t_'+i,bpm=60,meter='4/4',bars=3,category='soundtrack',loop=False,intro_bars=0,space='hall',tail_s=2); t=c.track('x',i,a,stem='x')
    for k,p in enumerate((mid,mid+4,mid+7)): t.note(p,k*4*.25*1 if False else k*1.0,3.8,accent=0)
    t.dyn([(0,70),(3,70)]); rep=O.R.render_cue(c,write=False); s=rep['_segs']; x=sum(s[next(iter(s))].values()).mean(1); out=[]
    for k,p in enumerate((mid,mid+4,mid+7)):
        y=x[int((k*4+1)*44100):int((k*4+3)*44100)]; 
        if len(y)<44100: continue
        S=np.abs(np.fft.rfft(y*np.hanning(len(y))))**2; f=np.fft.rfftfreq(len(y),1/44100); f0=440*2**((p-69)/12); b=(f>2000)&(f<9000); d=np.abs(f/f0-np.round(f/f0)); m=b&(d>.25); out.append(10*np.log10(S[m].sum()*2/S.sum()+1e-12))
    O.R.spectrogram(np.stack([x,x],1).astype(np.float32), f'out/solo_{i}.png', nm)
    y=x[int(1*44100):int(3*44100)]; S=np.abs(np.fft.rfft(y*np.hanning(len(y))))**2; f=np.fft.rfftfreq(len(y),1/44100); print('   ', ' '.join('%d:%.0f'%(b,10*np.log10(S[(f>b/1.41)&(f<b*1.41)].sum()/S.sum()+1e-12)) for b in (125,250,500,1000,2000,4000,8000)))
    print(nm.ljust(20),'noise', ' '.join('%6.1f'%v for v in out),flush=True)
