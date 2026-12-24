#!/bin/bash
# film.sh room tx ty '<script>' start dt n out.png [cols=6] [crop=110] [all]   script: "0:Right;.5:;.8:Right+Jump" ; "all" = every power
"$(dirname "$0")/u.sh" eval "return Trial.Film(\"$1\",$2,$3,\"$4\",${5}f,${6}f,$7,\"$8\",${9:-6},${10:-110},\"${11}\");" | sed 's/\\n/\n/g' | grep -v '^ *["{}]' | cut -c1-300; [ -f "$8" ] && sips -Z 1800 "$8" >/dev/null
