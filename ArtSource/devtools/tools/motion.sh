#!/bin/bash
# scripted play: run, jump, hit an enemy, get hurt. Logs numbers, grabs frames mid-action.
U=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/tools/u.sh
rm -f /Users/faaris/WORKSPACE/games/unstrung-unity/Screenshots/m_*.png
$U eval '
var g=Unstrung.Game.I; var D=Unstrung.GameInput.Drive; D.Clear(); Unstrung.GameInput.Driven=true; g.god=false;
var log=new System.Text.StringBuilder(); double t0=UnityEngine.Time.unscaledTimeAsDouble; int stage=0; float minY=0,x0=0,y0=0; Unstrung.Foe foe=null; float hp0=0; int php=0; int frames=0;
System.Action<string> cap=n=>UnityEngine.ScreenCapture.CaptureScreenshot("Screenshots/m_"+n+".png");
System.Action<float,float> put=(x,y)=>{ g.bead.Place(x,y); g.cam.Snap(new UnityEngine.Vector2(g.bead.cx,g.bead.cy),g.room); };
UnityEditor.EditorApplication.CallbackFunction f=null;
f=()=>{ if(!UnityEngine.Application.isPlaying){UnityEditor.EditorApplication.update-=f;return;}
 try{ double t=UnityEngine.Time.unscaledTimeAsDouble-t0; frames++;
 if(stage==0){ put(5*32,14*32+8); x0=g.bead.cx; D.Add(Unstrung.GameInput.B.Right); stage=1; }
 else if(stage==1&&t>.5){ log.Append("run px/s "+((g.bead.cx-x0)/t).ToString("0")+"; "); cap("run"); stage=2; }
 else if(stage==2&&t>.6){ y0=g.bead.cy; minY=y0; D.Add(Unstrung.GameInput.B.Jump); stage=3; }
 else if(stage==3){ minY=System.Math.Min(minY,g.bead.cy); if(t>.8&&t<.82) cap("jump"); if(t>1.5){ log.Append("jump tiles "+((y0-minY)/32).ToString("0.00")+"; landed "+(System.Math.Abs(g.bead.cy-y0)<40)+"; "); D.Clear(); stage=4; } }
 else if(stage==4&&t>1.7){ foreach(var e in g.ents) if(e is Unstrung.Foe q&&!q.dead&&(foe==null||q.cx<foe.cx)) foe=q; hp0=foe.hp; php=g.save.hp; put(foe.cx-84,14*32+8); D.Add(Unstrung.GameInput.B.Right); stage=5; }
 else if(stage==5&&t>1.74){ D.Remove(Unstrung.GameInput.B.Right); D.Add(Unstrung.GameInput.B.Attack); stage=6; }
 else if(stage==6&&t>1.80){ cap("hit1"); stage=7; }
 else if(stage==7&&t>1.85){ cap("hit2"); stage=8; }
 else if(stage==8&&t>2.3){ log.Append("foe hp "+hp0+"->"+foe.hp+"; "); D.Clear(); stage=9; }
 else if(stage>=9&&stage<17&&t>2.3+(stage-8)*.2){ if(foe.dead){ stage=17; } else { if(stage%2==1){ put(foe.cx-76,foe.cy-12); D.Add(Unstrung.GameInput.B.Attack);} else D.Clear(); stage++; } }
 else if(stage==17&&t>4.2){ D.Clear(); log.Append("foe dead "+foe.dead+"; "); foe=null; foreach(var e in g.ents) if(e is Unstrung.Foe q&&!q.dead) foe=q; php=g.save.hp; put(foe.cx,foe.cy-12); stage=18; }
 else if(stage==18&&t>4.3){ cap("hurt"); stage=19; }
 else if(stage==19&&t>4.8){ log.Append("touch hp "+php+"->"+g.save.hp+"; fps "+(frames/t).ToString("0")); UnityEngine.Debug.Log("MOTION "+log); g.god=true; UnityEditor.EditorApplication.update-=f; }
 }catch(System.Exception e){ UnityEngine.Debug.LogError("MOTION "+stage+" "+log+e); UnityEditor.EditorApplication.update-=f; } };
UnityEditor.EditorApplication.update+=f; return 1;' | head -c 1500
sleep 6; $U errors 6 log | grep -o 'MOTION[^"]*' ; $U errors 5 warn | grep -o '"counts":{[^}]*}'; ls /Users/faaris/WORKSPACE/games/unstrung-unity/Screenshots | grep m_
