#!/bin/bash
# モデルを並列で作り直す: bash Tools/models.sh [全部 | world:paving trees:sakura0 fox:fox ...]
cd "$(dirname "$0")/.."; B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 4.5/blender.exe}"
A="$*"; [ -z "$A" ] && A="props:torii props:lantern props:fence props:rocks props:step shrine:shrine shrine:hokora trees:sakura0 trees:sakura1 trees:sakura2 trees:plants world:terrain world:mountains world:paving world:misc world:layout garden:bridge garden:gate garden:stone garden:holy garden:door garden:hit garden:plan fox:fox koyo:koyo katana:all atori:bird kodama:mino kodama:uro kodama:mame kodama:rope village:houses village:house1 village:house2 village:bridge village:fence village:stairs village:boulders village:basin village:props village:cherry village:cedar village:keyaki village:shrubs village:ground village:mountains village:layout home:room home:bedroom home:bell home:mirror home:bento yashiro:herb yashiro:toy yashiro:steps yashiro:cup yashiro:great"
set -o pipefail; F=$(mktemp)
one() { local o r; o=$("$B" -b --factory-startup --python-exit-code 1 -P Tools/blender/${1%%:*}.py -- ${1##*:} 2>&1); r=$?; echo "$o" | grep -E "MODEL|Error|line [0-9]" | cut -c1-200; if [ $r -ne 0 ]; then echo "失敗: $1"; echo "$1" >> "$F"; fi; }
for a in $A; do while [ $(jobs -rp | wc -l) -ge 8 ]; do wait -n; done; one "$a" & done; wait
R=0; [ -s "$F" ] && R=1; rm -f "$F"; exit $R   # 1つでも失敗したら 1 を返す
