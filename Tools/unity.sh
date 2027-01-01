#!/bin/bash
# Unity をバッチで動かす: bash Tools/unity.sh 関数名 [追加の引数]  例) bash Tools/unity.sh Shots.BuildAndRun -shots title,fox
cd "$(dirname "$0")/.."; U="/c/Program Files/Unity/Hub/Editor/6000.3.31f1/Editor/Unity.exe"; M=$1; shift; L=Logs/$M.log; rm -f "$L"
case "$M" in SceneBuilder.Build|SceneBuilder.BuildSuikyo|SceneBuilder.BuildHyakki|MotionForge.Build|MotionForge.Register) set -- "$@" -quit;; esac   # 再生モードに入らないものは、終わったら閉じる
"$U" -batchmode -projectPath "$(pwd -W)" -executeMethod $M -logFile "$L" "$@"; R=$?
grep -E "error CS|Shader error|SAKURA|SHOT|BUILD|Exception|rror:" "$L" | grep -vE "ValidationExceptions|Licensing|Start importing" | sort | uniq -c | sort -rn | cut -c1-260 | head -${LINES_MAX:-24}; echo "exit $R"; exit $R   # Unity の終了コードをそのまま返す
