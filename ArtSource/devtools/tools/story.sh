#!/bin/bash
# story.sh out.png page wait : open the picture book at one page of the opening in the running game, and photograph it
T=$(dirname "$0"); $T/ui.sh $1 $3 "var t=Newtonsoft.Json.Linq.JObject.Parse(UnityEngine.Resources.Load<UnityEngine.TextAsset>(\"Data/story\").text); var a=t[\"intro\"].ToObject<string[]>(); G.hud.Story(\"\", a, \"intro\", null, ()=>{}); var F=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var st=G.hud.GetType().GetField(\"story\",F).GetValue(G.hud); st.GetType().GetField(\"i\").SetValue(st, $2)"
