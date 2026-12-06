#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
UNITY_EDITOR="${UNITY_EDITOR:-$(command -v Unity || command -v unity || true)}"
if [[ -z "$UNITY_EDITOR" || ! -x "$UNITY_EDITOR" ]]; then
  echo "Unity 6000.3.19f1 Editor를 찾지 못했습니다. Android Build Support 포함 설치 후 UNITY_EDITOR에 실행 파일 경로를 지정하세요." >&2
  exit 2
fi
mkdir -p Build
rm -f Build/FirstShrine-Unity-0.2.2.apk
"$UNITY_EDITOR" -batchmode -nographics -quit -buildTarget Android -projectPath "$PWD" -executeMethod FirstShrine.ShrineBuild.BuildAndroid -logFile "$PWD/Build/editor-build.log"
test -s Build/FirstShrine-Unity-0.2.2.apk
python3 Tests/verify_apk.py Build/FirstShrine-Unity-0.2.2.apk
