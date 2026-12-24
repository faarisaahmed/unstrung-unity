#!/bin/bash
# strip.sh <bossId> <attack|""|intro|stagger|die> <t1,t2,...> <out.png> [phase=1] [dx=-260] [cols=3]   Pictures of one move, at those seconds after it begins. Bead stands dx px from the boss. BOXES=true strip.sh ... also outlines what can be hit (green), what hurts (red), Bead (white).
"$(dirname "$0")/u.sh" eval "Unstrung.Boxes.On=${BOXES:-false}; var r_=Trial.Strip(\"$1\",\"$2\",\"$3\",\"$4\",${5:-1},${6:--260}f,\"\",${7:-3}); Unstrung.Boxes.On=false; return r_;" | sed 's/\\n/\n/g' | cut -c1-1200; sips -Z 1800 "$4" >/dev/null
