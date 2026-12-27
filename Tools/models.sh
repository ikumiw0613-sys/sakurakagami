#!/bin/bash
# モデルを並列で作り直す: bash Tools/models.sh [全部 | world:paving trees:sakura0 fox:fox ...]
cd "$(dirname "$0")/.."; B="${BLENDER:-/c/Program Files/Blender Foundation/Blender 4.5/blender.exe}"
A="$*"; [ -z "$A" ] && A="props:torii props:lantern props:fence props:rocks props:step shrine:shrine shrine:hokora trees:sakura0 trees:sakura1 trees:sakura2 trees:plants world:terrain world:mountains world:paving world:misc world:layout fox:fox"
for a in $A; do while [ $(jobs -rp | wc -l) -ge 8 ]; do wait -n; done; ("$B" -b --factory-startup -P Tools/blender/${a%%:*}.py -- ${a##*:} 2>&1 | grep -E "MODEL|Error|line [0-9]" | cut -c1-200) & done; wait
