
import json,sys,numpy as np,subprocess
A='/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/work/audio/'; R='/Users/faaris/WORKSPACE/games/unstrung-unity/Assets/Unstrung/Resources/Audio/'; meta=[]
for t in sys.argv[1:]:
    d=json.load(open(A+t+'.json')); sr=44100; order=d['seq']+d['seq'][d['loop']:]; intro=sum(d['lens'][k] for k in d['seq'][:d['loop']]); body=sum(d['lens'][k] for k in d['seq'][d['loop']:])
    order.append(d['seq'][d['loop']]); N=int((intro+2*body+1)*sr); out=np.zeros((N,2),np.float32); at=0.0
    for k in order:
        x=np.fromfile(A+t+'.'+k+'.f32',np.float32).reshape(-1,2); o=int(round(at*sr)); n=min(len(x),N-o); out[o:o+n]+=x[:n]; at+=d['lens'][k]
    out*=.8/np.abs(out).max(); import wave as W; w=W.open(A+t+'.wav','wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(44100); w.writeframes((np.clip(out,-1,1)*32767).astype('<i2').tobytes()); w.close(); subprocess.run(['oggenc','-Q','-q','5','-o',R+'Music/'+t+'.ogg',A+t+'.wav'],check=True); meta.append(f'{t} {intro:.6f} {body:.6f}'); print(t,'intro',round(intro,1),'loop',round(body,1),'rms',float(np.sqrt((out**2).mean())))
import fcntl
lk=open(A+'lock','w'); fcntl.flock(lk,fcntl.LOCK_EX); old={l.split()[0]:l for l in open(R+'loops.txt').read().split('\n') if l.strip()}
for m in meta: old[m.split()[0]]=m
open(R+'loops.txt','w').write('\n'.join(old.values()))
