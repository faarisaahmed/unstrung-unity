#!/bin/bash
# freeze Bead at points through each swing and grab frames, then crop into one sheet
U=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/tools/u.sh; S=/Users/faaris/WORKSPACE/games/unstrung-unity/Screenshots; rm -f $S/s_*.png
$U eval '
var g=Unstrung.Game.I; g.god=true; var B=typeof(Unstrung.Bead); var F=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
var atk=B.GetField("atkT",F); var sw=B.GetField("sweep",F); var fin=B.GetField("finisher",F); var dir=B.GetField("dir",F); var stop=typeof(Unstrung.Game).GetField("stop",F);
g.bead.Place(30*32,14*32+8); g.cam.Snap(new UnityEngine.Vector2(g.bead.cx,g.bead.cy),g.room);
var poses=new System.Collections.Generic.List<object[]>(); foreach(var t in new[]{.012f,.03f,.05f,.075f,.11f,.16f,.21f,.26f}) { poses.Add(new object[]{t,1f,false,new UnityEngine.Vector2Int(1,0)}); poses.Add(new object[]{t,1f,true,new UnityEngine.Vector2Int(1,0)}); } foreach(var t in new[]{.02f,.05f,.08f,.16f}) { poses.Add(new object[]{t,-1f,false,new UnityEngine.Vector2Int(1,0)}); poses.Add(new object[]{t,1f,false,new UnityEngine.Vector2Int(0,-1)}); }
int i=0,w=0; UnityEditor.EditorApplication.CallbackFunction f=null; int last=-1;
f=()=>{ if(UnityEngine.Time.frameCount==last) return; last=UnityEngine.Time.frameCount; if(i>=poses.Count){ stop.SetValue(g,0f); atk.SetValue(g.bead,-1f); UnityEditor.EditorApplication.update-=f; return; } var p=poses[i]; stop.SetValue(g,9f); atk.SetValue(g.bead,p[0]); sw.SetValue(g.bead,p[1]); fin.SetValue(g.bead,p[2]); dir.SetValue(g.bead,p[3]); w++; if(w==2) UnityEngine.ScreenCapture.CaptureScreenshot("Screenshots/s_"+i.ToString("00")+".png"); if(w>=4){ w=0; i++; } };
UnityEditor.EditorApplication.update+=f; return 1;' >/dev/null
sleep 6; python3 - <<'P'
import glob; from PIL import Image
fs=sorted(glob.glob('/Users/faaris/WORKSPACE/games/unstrung-unity/Screenshots/s_*.png')); print(len(fs))
W=H=340; im=Image.new('RGB',(W*6,H*4))
for i,f in enumerate(fs[:24]):
    a=Image.open(f).convert('RGB'); cx,cy=a.width//2,int(a.height*.68); a=a.crop((cx-190,cy-210,cx+230,cy+210)).resize((W,H)); im.paste(a,((i%6)*W,(i//6)*H))
im.save('/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/work/swing.png')
P
