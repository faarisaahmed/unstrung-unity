#!/bin/bash
# u.sh recompile | eval '<code>' | shot <file> | errors | cmd ...
export UNITY_PROJECT_PATH=/Users/faaris/WORKSPACE/games/unstrung-unity UNITY_NO_AGENT_HINTS=1
P="--caller plugin --skill unity-cli"
case $1 in
 recompile) unity recompile --format json 2>/dev/null | python3 -c "
import json,sys
d=json.load(sys.stdin); print('success',d['success']); s=json.dumps(d.get('data') or d['errors'],indent=0); 
print(s[:5000])";;
 eval) for i in $(seq 1 60); do [ -f "$(dirname "$0")/../work/BUSY" ] && [ -z "$MINE" ] && sleep 3 || break; done; unity command script eval $P --format json -- --code "$2" 2>&1 | python3 -c "
import json,sys
t=sys.stdin.read()
print(t[:4000])";;
 shot) unity command capture game_view $P --format json -- --source screen --width 1600 --height 900 --output-path "$2" 2>&1 | head -c 600;;
 errors) unity command console get $P --format json -- --tail ${2:-30} --level ${3:-error} 2>&1 | head -c 5000;;
 *) unity command "$@" $P --format json 2>&1 | head -c 4000;;
esac
