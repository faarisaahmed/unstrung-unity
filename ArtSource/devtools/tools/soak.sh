#!/bin/bash
# soak.sh <bossId> [seconds=45] [phase=1] [god=true]   A long simulated fight: the mix of attacks, stuck scripts, escapes, errors, and (god=false) how often Bead is hit.
"$(dirname "$0")/u.sh" eval "return Trial.Soak(\"$1\",${2:-45}f,${3:-1},\"\",${4:-true});" | sed 's/\\n/\n/g' | cut -c1-2500
