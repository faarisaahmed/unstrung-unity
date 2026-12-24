#!/bin/bash
# duel.sh "id id" [seconds] [phase] [polish 0-4]   a robot that dodges and swings fights each boss; polish = how many times the tinsmith has sharpened the needle
T=$(dirname "$0"); for id in $1; do $T/u.sh eval "return Duelist.Fight(\"$id\",${2:-150},${3:-1},\"sap dash dbljump glide\",${4:-0});"; done
