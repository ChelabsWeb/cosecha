#!/usr/bin/env bash
# unity.sh <etiqueta> <log> [args...] — corre Unity en batch por la cola pesada, sobre el proyecto donde está este script
# (así sirve igual en un worktree). El log queda en Logs/<log> de ese proyecto.
etq="$1"; log="$2"; shift 2
raiz="$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd)"
mkdir -p "$raiz/Logs"
bash ~/.claude/harness/pesado "$etq" -- "/c/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe" -batchmode -projectPath "$raiz" -logFile "$raiz/Logs/$log" "$@"
rc=$?
echo "rc=$rc"
grep -E "Access token is unavailable|No valid Unity|error CS|Shader error|\[Cosecha\]|Exception|error:" "$raiz/Logs/$log" | grep -v "^\s*$" | head -40
exit $rc
