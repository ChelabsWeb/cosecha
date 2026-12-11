#!/usr/bin/env bash
# unity.sh <etiqueta> <log> [args...] — corre Unity en batch por la cola pesada
etq="$1"; log="$2"; shift 2
bash ~/.claude/harness/pesado "$etq" -- "/c/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe" -batchmode -projectPath "C:/Users/Usuario/cosecha-unity" -logFile "C:/Users/Usuario/cosecha-unity/Logs/$log" "$@"
rc=$?
echo "rc=$rc"
grep -E "Access token is unavailable|No valid Unity|error CS|Shader error|\[Cosecha\]|Exception|error:" "Logs/$log" | grep -v "^\s*$" | head -40
exit $rc
