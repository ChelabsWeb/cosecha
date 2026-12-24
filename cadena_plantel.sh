#!/usr/bin/env bash
cd /c/Users/Usuario/cosecha-unity
OUT=C:/Users/Usuario/cosecha-unity/Capturas/plantel
echo "== ESCENA"; ./unity.sh cosecha-escena escena.log -quit -executeMethod Cosecha.EditorTools.SceneBuilder.BuildBatch || { echo "FALLO ESCENA"; exit 1; }
echo "== BUILD"; ./unity.sh cosecha-build plantel.log -quit -executeMethod Cosecha.EditorTools.BuildTool.Windows -buildOut Build/Plantel/Cosecha.exe || { echo "FALLO BUILD"; exit 1; }
grep -E "Build Succeeded|Build Failed|errores" Logs/plantel.log | head -3
for modo in plantel peones; do
  echo "== SHOTS $modo"
  bash ~/.claude/harness/pesado cosecha-shots -- Build/Plantel/Cosecha.exe -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "C:/Users/Usuario/cosecha-unity/Logs/shots_$modo.log" -autoshot-$modo $OUT
  echo "rc=$?"; grep "\[Cosecha\] AutoShot\|Exception\|NullReference" Logs/shots_$modo.log | head -8
done
echo "== GORDO"; ./unity.sh cosecha-shots shots.log -quit -executeMethod Cosecha.EditorTools.CaptureTool.CaptureBatch -shots gordo_cerca -out $OUT -w 3200 -h 1800
echo "== TESTS"; ./unity.sh cosecha-tests tests.log -runTests -testPlatform EditMode -testResults C:/Users/Usuario/cosecha-unity/Logs/tests.xml
grep -o '<test-run [^>]*' Logs/tests.xml | head -1
echo "== FIN"
