#!/bin/bash
# boss.sh <File.cs ...>  : compile boss (or npc) code privately and load it into the running game. No project recompile, no play mode restart.
P=/Users/faaris/WORKSPACE/games/unstrung-unity; E=~/Applications/Unity/Hub/Editor/6000.0.50f1/Unity.app/Contents; T=$P/ArtSource/devtools; n=B_$(date +%s)_$$; out=$T/work/dll/$n.dll; mkdir -p $T/work/dll
files=(); for f in "$@"; do files+=("$(cd "$(dirname "$f")"; pwd)/$(basename "$f")"); done
cd $P; { grep -E '^-(r:|reference|define|langversion|nostdlib|unsafe)' $(ls -t Library/Bee/artifacts/*E.dag/Assembly-CSharp.rsp | head -1) | sed 's/^-r:/-r:/'; echo "-r:\"$P/Library/ScriptAssemblies/Assembly-CSharp.dll\""; echo "-target:library -nologo -nowarn:0169,0649,0414,0219,0168,0436 -debug:embedded -deterministic- -out:\"$out\""; for f in "${files[@]}"; do echo "\"$f\""; done; } > $out.rsp
"$E/NetCoreRuntime/dotnet" exec "$E/DotNetSdkRoslyn/csc.dll" @$out.rsp 2>&1 | grep -E "error|Unhandled" | sed "s#$P/##" | sort -u | cut -c1-260 | head -30
rm -f $out.rsp; [ -f $out ] && "$T/tools/u.sh" eval "return Trial.Dll(\"$out\");" || exit 1
