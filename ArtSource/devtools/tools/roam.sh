#!/bin/bash
# roam.sh area [seconds per room]  : let the robot player loose in every room of an area and print what went wrong.
T=$(dirname "$0"); O=$(cd $T/../work; pwd)/roam_$1.txt; rm -f $O; $T/u.sh eval "Roam.Area(\"$1\",${2:-14}f,\"$O\"); return 1;" >/dev/null; cat $O 2>/dev/null || $T/u.sh errors 5
