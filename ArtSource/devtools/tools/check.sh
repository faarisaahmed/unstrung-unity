#!/bin/bash
# check.sh [extra.cs ...]  : compile the whole game plus these files privately; prints errors or OK. Changes nothing, runs nothing.
P=/Users/faaris/WORKSPACE/games/unstrung-unity; E=~/Applications/Unity/Hub/Editor/6000.0.50f1/Unity.app/Contents; o=$P/ArtSource/devtools/work/check_$$; X=(); for f in "$@"; do X+=("$(cd "$(dirname "$f")"; pwd)/$(basename "$f")"); done
cd $P; { grep -E '^-(r:|reference|define|langversion|nostdlib|unsafe)' $(ls -t Library/Bee/artifacts/*E.dag/Assembly-CSharp.rsp | head -1); echo "-target:library -nologo -nowarn:0169,0649,0414,0219,0168 -out:\"$o.dll\""; find $P/Assets/Unstrung/Scripts -name '*.cs' | sed 's/.*/"&"/'; for f in "${X[@]}"; do echo "\"$f\""; done; } > $o.rsp
r=$("$E/NetCoreRuntime/dotnet" exec "$E/DotNetSdkRoslyn/csc.dll" @$o.rsp 2>&1 | grep -E "error|Unhandled" | sed "s#$P/##" | sort -u | cut -c1-260 | head -30); rm -f $o.*; [ -n "$r" ] && { echo "$r"; exit 1; }; echo OK
