#!/bin/bash
# stop, recompile, start play mode with saving off
T=/Users/faaris/WORKSPACE/games/unstrung-unity/ArtSource/devtools/tools; U=$T/u.sh; export UNITY_PROJECT_PATH=/Users/faaris/WORKSPACE/games/unstrung-unity UNITY_NO_AGENT_HINTS=1
export MINE=1; touch $T/../work/BUSY; trap "rm -f $T/../work/BUSY" EXIT
$U editor.playmode stop >/dev/null; $T/cc.sh || exit 1
$U editor set_auto_tick >/dev/null; $U editor.playmode set_run_in_background >/dev/null
$U eval 'UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1600,900,"dbg"); return 1;' >/dev/null
# mute the editor itself BEFORE the game starts, and do not start at all if that failed: the title music is audible otherwise
$U eval 'UnityEditor.EditorUtility.audioMasterMute = true; return "muted " + UnityEditor.EditorUtility.audioMasterMute;' | grep -q 'muted True' || { echo 'could not mute, not starting'; exit 1; }
$U editor.playmode start >/dev/null; unity status --until-ready --timeout 40 --format json >/dev/null 2>&1; sleep 1
$U eval 'Unstrung.Save.NoDisk=true; Unstrung.GameInput.Driven=true; UnityEngine.AudioListener.volume=0; return Unstrung.Game.I.mode+" "+UnityEngine.Time.frameCount;' | grep -E 'result|message|value' | head -5
