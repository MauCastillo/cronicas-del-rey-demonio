#!/usr/bin/env bash
set -euo pipefail
project="$(cd "$(dirname "$0")/.." && pwd)"
editor_version="$(awk '/m_EditorVersion:/{print $2}' "$project/ProjectSettings/ProjectVersion.txt")"
unity="${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/$editor_version/Unity.app/Contents/MacOS/Unity}"
mkdir -p "$project/Builds"
"$unity" -batchmode -nographics -projectPath "$project" -runTests -testPlatform EditMode \
  -testResults "$project/Builds/editmode.xml" -logFile "$project/Builds/editmode.log"
"$unity" -batchmode -projectPath "$project" -runTests -testPlatform PlayMode \
  -testResults "$project/Builds/playmode.xml" -logFile "$project/Builds/playmode.log"
