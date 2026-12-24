#!/bin/bash
# art.sh <sheet.png> <prefix...>  : draw the sprites whose names start with these, make a contact sheet, and hand them to the running game.
S=$1; shift; cd "$(dirname "$0")/../.."; node render.mjs --sheet "$S" "$@" 2>&1 | grep -iE "error|warn|no sprite|cannot|not defined" | head -20; sips -Z 1800 "$S" >/dev/null; devtools/tools/u.sh eval "return Trial.Fresh(\"$*\");"
